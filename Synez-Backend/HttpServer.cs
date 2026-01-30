using System.Net;
using System.Text;
using System.Text.Json;

namespace SynezBackend;

public class HttpServer
{
    private const int Port = 8080;
    private HttpListener? listener;

    public void Start()
    {
        listener = new HttpListener();
        listener.Prefixes.Add($"http://localhost:{Port}/");
        listener.Start();

        Task.Run(() => ListenAsync());
        Console.WriteLine($"HTTP Server started on port {Port}");
    }

    private async Task ListenAsync()
    {
        while (listener != null && listener.IsListening)
        {
            try
            {
                var context = await listener.GetContextAsync();
                _ = Task.Run(() => ProcessRequestAsync(context));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"HTTP Server Error: {ex.Message}");
            }
        }
    }

    private async Task ProcessRequestAsync(HttpListenerContext context)
    {
        var request = context.Request;
        var response = context.Response;

        // CORS headers
        response.Headers.Add("Access-Control-Allow-Origin", "*");
        response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
        response.Headers.Add("Access-Control-Allow-Headers", "Content-Type");

        try
        {
            if (request.HttpMethod == "OPTIONS")
            {
                response.StatusCode = 200;
                response.Close();
                return;
            }

            if (request.Url?.AbsolutePath == "/api/status" && request.HttpMethod == "GET")
            {
                await SendResponse(response, new { status = "running", version = "1.0.0-mini" });
            }
            else if (request.Url?.AbsolutePath == "/api/execute" && request.HttpMethod == "POST")
            {
                // Read request body
                using var reader = new StreamReader(request.InputStream);
                var body = await reader.ReadToEndAsync();
                var data = JsonSerializer.Deserialize<Dictionary<string, object>>(body);

                if (data != null && data.ContainsKey("command"))
                {
                    string command = data["command"].ToString() ?? "";

                    // Execute the command via Program
                    var result = await Program.ExecuteCommandWrapper(command);

                    await SendResponse(response, result);
                }
                else
                {
                    await SendResponse(response, new { success = false, message = "Missing command parameter" });
                }
            }
            else
            {
                response.StatusCode = 404;
                await SendResponse(response, new { error = "Not found" });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"HTTP Request Error: {ex.Message}");
            response.StatusCode = 500;
            await SendResponse(response, new { success = false, message = ex.Message });
        }
    }

    private async Task SendResponse(HttpListenerResponse response, object data)
    {
        var json = JsonSerializer.Serialize(data);
        var buffer = Encoding.UTF8.GetBytes(json);

        response.ContentType = "application/json";
        response.ContentLength64 = buffer.Length;

        await response.OutputStream.WriteAsync(buffer);
        response.OutputStream.Close();
    }

    public void Stop()
    {
        listener?.Stop();
        listener?.Close();
    }
}
