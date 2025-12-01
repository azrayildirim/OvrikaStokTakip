using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace OvrikaStokTakip.Services
{
    public class BarcodeReceivedEventArgs : EventArgs
    {
        public string Barcode { get; set; } = string.Empty;
        public string SourceIp { get; set; } = string.Empty;
    }

    public class HttpBarcodeListener
    {
        private HttpListener? _listener;
        private readonly int _port;
        private readonly string? _allowedSourceIp;
        private readonly string? _bindLocalIp;
        private CancellationTokenSource? _cancellationTokenSource;
        private Task? _listenerTask;

        public event EventHandler<BarcodeReceivedEventArgs>? BarcodeReceived;
        public event EventHandler<string>? LogReceived;

        public HttpBarcodeListener(int port, string? allowedSourceIp = null, string? bindLocalIp = null)
        {
            _port = port;
            _allowedSourceIp = string.IsNullOrWhiteSpace(allowedSourceIp) ? null : allowedSourceIp;
            _bindLocalIp = string.IsNullOrWhiteSpace(bindLocalIp) ? null : bindLocalIp;
        }

        public Task StartAsync()
        {
            _cancellationTokenSource = new CancellationTokenSource();
            _listener = new HttpListener();

            var prefix = $"http://+:{_port}/";
            
            _listener.Prefixes.Add(prefix);
            LogReceived?.Invoke(this, $"HttpListener prefix eklendi: {prefix} (Tüm ağ arayüzleri dinleniyor)");

            try
            {
                _listener.Start();
                LogReceived?.Invoke(this, $"HttpListener başarıyla başlatıldı. Port: {_port}");
            }
            catch (HttpListenerException hlex)
            {
                if (hlex.ErrorCode == 5)
                {
                    LogReceived?.Invoke(this, "YÖNETİCİ İZNİ GEREKLİ: http://+ prefix'ini kullanmak için uygulamayı Yönetici Olarak Çalıştırın.");
                    LogReceived?.Invoke(this, $"Veya CMD'yi yönetici olarak açıp şu komutu girin: netsh http add urlacl url=http://+:{_port}/ user=Everyone");
                    
                    _listener.Prefixes.Clear();
                    var fallbackPrefix = _bindLocalIp != null ? $"http://{_bindLocalIp}:{_port}/" : $"http://localhost:{_port}/";
                    _listener.Prefixes.Add(fallbackPrefix);
                    LogReceived?.Invoke(this, $"Fallback prefix deneniyor: {fallbackPrefix}");
                    try 
                    {
                        _listener.Start();
                        LogReceived?.Invoke(this, "Fallback modunda başlatıldı. Dış ağdan erişim çalışmayabilir.");
                    }
                    catch
                    {
                         throw new Exception($"HttpListener başlatılamadı (Erişim Reddedildi): {hlex.Message}. Lütfen Yönetici Olarak Çalıştırın.", hlex);
                    }
                }
                else
                {
                    LogReceived?.Invoke(this, $"Listener start hatası (HttpListenerException): {hlex.Message} (ErrorCode: {hlex.ErrorCode})");
                    throw new Exception($"HttpListener başlatılamadı: {hlex.Message}", hlex);
                }
            }
            catch (Exception ex)
            {
                LogReceived?.Invoke(this, $"Listener start hatası: {ex.Message}");
                throw;
            }

            _listenerTask = Task.Run(() => ListenAsync(_cancellationTokenSource.Token));
            return Task.CompletedTask;
        }

        private async Task ListenAsync(CancellationToken cancellationToken)
        {
            LogReceived?.Invoke(this, "Listen loop başladı.");
            while (!cancellationToken.IsCancellationRequested && _listener != null && _listener.IsListening)
            {
                try
                {
                    var context = await _listener.GetContextAsync();
                    _ = Task.Run(() => HandleRequest(context));
                }
                catch (HttpListenerException hlex)
                {
                    LogReceived?.Invoke(this, $"HttpListenerException: {hlex.Message}");
                    if (hlex.ErrorCode == 995) break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    LogReceived?.Invoke(this, $"Listen hata: {ex.Message}");
                    if (cancellationToken.IsCancellationRequested) break;
                }
            }
        }

        private async Task HandleRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            string sourceIp = request.RemoteEndPoint?.Address?.ToString() ?? "Bilinmiyor";

            LogReceived?.Invoke(this, $"Gelen istek: {request.HttpMethod} {request.Url?.AbsolutePath} - Kaynak: {sourceIp}");

            try
            {
                if (!string.IsNullOrEmpty(_allowedSourceIp) && sourceIp != "Bilinmiyor")
                {
                    if (sourceIp != _allowedSourceIp)
                    {
                        LogReceived?.Invoke(this, $"Reddedildi (kaynak IP uyuşmuyor): {sourceIp} != {_allowedSourceIp}");
                        response.StatusCode = 403;
                        response.Close();
                        return;
                    }
                }

                response.AddHeader("Access-Control-Allow-Origin", "*");
                response.AddHeader("Access-Control-Allow-Methods", "POST, GET, OPTIONS");
                response.AddHeader("Access-Control-Allow-Headers", "Content-Type");
                response.AddHeader("Access-Control-Max-Age", "1728000");

                if (request.HttpMethod == "OPTIONS")
                {
                    response.StatusCode = 200;
                    response.Close();
                    return;
                }

                string barcode = string.Empty;

                if (request.HttpMethod == "POST")
                {
                    using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
                    var body = await reader.ReadToEndAsync();
                    
                    if (!string.IsNullOrEmpty(body))
                    {
                        try {
                            var json = JsonConvert.DeserializeObject<dynamic>(body);
                            if (json != null) {
                                barcode = (string)(json.barcode ?? json.data ?? body.Trim());
                            } else {
                                barcode = body.Trim();
                            }
                        } catch {
                            barcode = body.Trim();
                        }
                    }
                }
                else if (request.HttpMethod == "GET")
                {
                   barcode = request.QueryString["data"] ?? request.QueryString["barcode"] ?? string.Empty;
                   
                   if (string.IsNullOrEmpty(barcode)) {
                       if (request.Url?.AbsolutePath == "/health") {
                           byte[] ok = Encoding.UTF8.GetBytes("OK");
                           response.OutputStream.Write(ok, 0, ok.Length);
                           response.Close();
                           return;
                       }
                   }
                }

                if (!string.IsNullOrEmpty(barcode))
                {
                    BarcodeReceived?.Invoke(this, new BarcodeReceivedEventArgs
                    {
                        Barcode = barcode,
                        SourceIp = sourceIp
                    });

                    var successResponse = JsonConvert.SerializeObject(new { success = true, message = "OK" });
                    var responseBytes = Encoding.UTF8.GetBytes(successResponse);
                    response.ContentType = "application/json";
                    response.StatusCode = 200;
                    response.ContentLength64 = responseBytes.Length;
                    await response.OutputStream.WriteAsync(responseBytes, 0, responseBytes.Length);
                }
                else
                {
                    var errorResponse = "No barcode data found";
                    var responseBytes = Encoding.UTF8.GetBytes(errorResponse);
                    response.StatusCode = 400;
                    response.ContentLength64 = responseBytes.Length;
                    await response.OutputStream.WriteAsync(responseBytes, 0, responseBytes.Length);
                }
            }
            catch (Exception ex)
            {
                LogReceived?.Invoke(this, $"HandleRequest hata: {ex.Message}");
                response.StatusCode = 500;
            }
            finally
            {
                response.Close();
            }
        }

        public async Task StopAsync()
        {
            try
            {
                _cancellationTokenSource?.Cancel();
                if (_listener != null && _listener.IsListening)
                {
                    _listener.Stop();
                    _listener.Close();
                }
                if (_listenerTask != null) await _listenerTask;
            }
            catch (Exception ex)
            {
                LogReceived?.Invoke(this, $"StopAsync hata: {ex.Message}");
            }
        }
    }
}
