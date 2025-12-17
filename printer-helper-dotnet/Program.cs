using System.Drawing.Printing;
using System.Net.Http;
using System.Text.Json;
using System.Diagnostics;
using System.Text;
using System.Drawing.Imaging;
using printer_helper_dotnet;

var builder = WebApplication.CreateBuilder(args);

// Allow calls from the Next.js frontend (localhost, ngrok, and Vercel)
const string CorsPolicyName = "AllowFrontend";
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        policy.WithOrigins(
                "http://localhost:3003",
                "https://localhost:3003",
                "http://127.0.0.1:3003"
              )
              .SetIsOriginAllowed(origin => 
              {
                  // Allow localhost, ngrok URLs, and Vercel domains
                  return origin.Contains("localhost") || 
                         origin.Contains("127.0.0.1") || 
                         origin.Contains("ngrok") ||
                         origin.Contains("ngrok-free.app") ||
                         origin.Contains("ngrok.io") ||
                         origin.Contains("vercel.app") ||
                         origin.Contains("vercel.sh");
              })
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors(CorsPolicyName);

// Simple health check
app.MapGet("/", () => Results.Ok("Printer helper is running."));

// GET /printers  ->  ["Epson TM-T20II (Network)", "Microsoft Print to PDF", ...]
app.MapGet("/printers", () =>
{
    var printers = new List<string>();
    foreach (string printerName in PrinterSettings.InstalledPrinters)
    {
        printers.Add(printerName);
    }

    return Results.Ok(printers);
});

var httpClient = new HttpClient
{
    Timeout = TimeSpan.FromSeconds(1)
};

string logPath = @"d:\Whizz Marketing Project\Printer\.cursor\debug.log";

void LogDebug(string hypothesisId, string location, string message, object data)
{
    try
    {
        var payload = new
        {
            sessionId = "debug-session",
            runId = "discover-pre-fix-1",
            hypothesisId,
            location,
            message,
            data,
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        var line = JsonSerializer.Serialize(payload) + Environment.NewLine;
        File.AppendAllText(logPath, line);
    }
    catch
    {
        // ignore logging errors
    }
}

// GET /discover-printers?ip=192.168.1.58&subnetMask=255.255.255.0&gateway=192.168.1.1
// Tests ONLY the provided IP address on common ports and returns the same IP with detected port
app.MapGet("/discover-printers", async (HttpRequest request) =>
{
    var query = request.Query;
    var ipStr = query["ip"].FirstOrDefault();
    var subnetMaskStr = query["subnetMask"].FirstOrDefault();
    var gatewayStr = query["gateway"].FirstOrDefault();

    if (string.IsNullOrEmpty(ipStr))
    {
        return Results.BadRequest("IP address is required (e.g., ?ip=192.168.1.58)");
}

    // Parse IP address
    if (!System.Net.IPAddress.TryParse(ipStr, out var ipAddress))
    {
        return Results.BadRequest("Invalid IP address format.");
    }

    LogDebug("H_DISCOVER_1", "Program.cs:/discover-printers", "Testing specific IP for ePOS-Print ports",
        new { ipStr, subnetMaskStr, gatewayStr });

    var portsToTry = new[] { 8008, 80, 8043, 9001 }; // Common ePOS-Print ports (8008 is most common for SDK)
    var tasks = new List<Task<DiscoveredPrinter?>>();

    // Test ONLY the provided IP on each port
    foreach (var port in portsToTry)
    {
        tasks.Add(CheckIpAsync(ipStr, port));
    }

    var results = await Task.WhenAll(tasks);
    var found = results.Where(p => p is not null).FirstOrDefault(); // Return first port that works

    if (found == null)
    {
        LogDebug("H_DISCOVER_2", "Program.cs:/discover-printers", "No ePOS-Print service found on provided IP",
            new { ipStr });
        return Results.Ok(new List<DiscoveredPrinter>()); // Return empty list if nothing found
    }

    LogDebug("H_DISCOVER_2", "Program.cs:/discover-printers", "ePOS-Print service found",
        new { ipStr, port = found.Port });

    // Return the SAME IP with the detected port
    return Results.Ok(new List<DiscoveredPrinter> { found });
});

async Task<DiscoveredPrinter?> CheckIpAsync(string ip, int port)
{
    try
    {
        // Try the known Epson ePOS-Print endpoint on this specific port
        var serviceUrl = $"http://{ip}:{port}/cgi-bin/epos/service.cgi?devid=local_printer&timeout=1000&printmode=0";
        var serviceResponse = await httpClient.GetAsync(serviceUrl);
        
        // 200, 400, or even 401 (auth required) suggests ePOS-Print service exists
        if (serviceResponse.IsSuccessStatusCode || 
            (int)serviceResponse.StatusCode == 400 || 
            (int)serviceResponse.StatusCode == 401)
        {
            LogDebug("H_DISCOVER_3", "Program.cs:CheckIpAsync", "ePOS-Print service detected",
                new { ip, port, status = (int)serviceResponse.StatusCode });
            return new DiscoveredPrinter(ip, port, "Epson ePOS-Print");
        }

        // Also try root HTTP endpoint - sometimes ePOS info is in headers or redirect
        var rootUrl = $"http://{ip}:{port}/";
        var rootResponse = await httpClient.GetAsync(rootUrl);
        
        if (rootResponse.IsSuccessStatusCode)
        {
            var content = await rootResponse.Content.ReadAsStringAsync();
            var headers = rootResponse.Headers.ToString();

            // Check content or headers for Epson indicators
            if (content.Contains("EPSON", StringComparison.OrdinalIgnoreCase) ||
                content.Contains("TM-T", StringComparison.OrdinalIgnoreCase) ||
                content.Contains("ePOS-Print", StringComparison.OrdinalIgnoreCase) ||
                headers.Contains("EPSON", StringComparison.OrdinalIgnoreCase) ||
                headers.Contains("ePOS", StringComparison.OrdinalIgnoreCase))
            {
                LogDebug("H_DISCOVER_4", "Program.cs:CheckIpAsync", "Potential Epson device found",
                    new { ip, port });
                return new DiscoveredPrinter(ip, port, "Epson device");
            }
        }
    }
    catch
    {
        // ignore unreachable hosts / timeouts
    }

    return null;
}

// POST /print-images?printerIp=192.168.1.58&printerPort=80&deviceId=local_printer
// Body: JSON with array of base64 image strings: {"images": ["data:image/png;base64,...", ...]}
app.MapPost("/print-images", async (HttpRequest request) =>
{
    try
    {
        // Get printer connection info from query params (required - no Windows driver needed)
        var printerIp = request.Query["printerIp"].FirstOrDefault();
        var printerPort = request.Query["printerPort"].FirstOrDefault();
        var deviceId = request.Query["deviceId"].FirstOrDefault() ?? "local_printer";

        // Validate and set defaults
        if (string.IsNullOrWhiteSpace(printerIp))
        {
            var errorMsg = $"printerIp parameter is required (e.g., ?printerIp=192.168.1.58&printerPort=80&deviceId=local_printer). Received: '{printerIp ?? "null"}'";
            Console.WriteLine($"[Print-Images] ERROR: {errorMsg}");
            return Results.BadRequest(errorMsg);
        }

        // Ensure port is valid (default to 80 if empty or invalid)
        if (string.IsNullOrWhiteSpace(printerPort) || !int.TryParse(printerPort, out var portNum) || portNum <= 0 || portNum > 65535)
        {
            Console.WriteLine($"[Print-Images] WARNING: Invalid port '{printerPort}', defaulting to 80");
            printerPort = "80";
        }

        // Validate IP format
        if (!System.Net.IPAddress.TryParse(printerIp, out _) && !System.Uri.CheckHostName(printerIp).Equals(System.UriHostNameType.Dns))
        {
            var errorMsg = $"Invalid printer IP address format: '{printerIp}'";
            Console.WriteLine($"[Print-Images] ERROR: {errorMsg}");
            return Results.BadRequest(errorMsg);
        }

        // Log the values we're using (for debugging)
        Console.WriteLine($"[Print-Images] printerIp={printerIp}, printerPort={printerPort}, deviceId={deviceId}");

        // Read JSON body with base64 images
        using var reader = new StreamReader(request.Body, Encoding.UTF8);
        var body = await reader.ReadToEndAsync();
        var jsonDoc = JsonDocument.Parse(body);
        
        if (!jsonDoc.RootElement.TryGetProperty("images", out var imagesElement) || imagesElement.ValueKind != JsonValueKind.Array)
        {
            return Results.BadRequest("Request body must contain 'images' array with base64 image strings.");
        }

        var eposClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        // Validate URL construction
        if (string.IsNullOrWhiteSpace(printerIp) || string.IsNullOrWhiteSpace(printerPort))
        {
            var errorMsg = $"Cannot construct printer URL: printerIp='{printerIp}', printerPort='{printerPort}'";
            Console.WriteLine($"[Print-Images] ERROR: {errorMsg}");
            return Results.BadRequest(errorMsg);
        }

        var baseUrl = $"http://{printerIp}:{printerPort}";
        Console.WriteLine($"[Print-Images] baseUrl={baseUrl}");
        var pageCount = imagesElement.GetArrayLength();

        // Process each image
        foreach (var imageElement in imagesElement.EnumerateArray())
        {
            var imageDataUrl = imageElement.GetString();
            if (string.IsNullOrEmpty(imageDataUrl))
                continue;

            // Extract base64 data from data URL (format: "data:image/png;base64,<base64>")
            var base64Image = imageDataUrl.Contains(",") 
                ? imageDataUrl.Split(',')[1] 
                : imageDataUrl;

            // Decode base64 to get image dimensions
            var imageBytes = Convert.FromBase64String(base64Image);
            using var imgStream = new MemoryStream(imageBytes);
            using var image = System.Drawing.Image.FromStream(imgStream);
            
            // Thermal printer width (80mm = ~300px at 180dpi)
            const int thermalWidth = 300;

            // Send image to Epson ePOS-Print service via HTTP POST
            // Format: POST /cgi-bin/epos/service.cgi with JSON payload
            var eposPayload = new
            {
                method = "printImage",
                @params = new[]
                {
                    new
                    {
                        devid = deviceId,
                        timeout = 10000,
                        printmode = "0",
                        image = base64Image,
                        x = 0,
                        y = 0,
                        width = thermalWidth,
                        height = image.Height
                    }
                },
                id = Guid.NewGuid().ToString()
            };

            var jsonPayload = JsonSerializer.Serialize(eposPayload);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            // Validate URL before making request
            if (string.IsNullOrWhiteSpace(printerIp) || string.IsNullOrWhiteSpace(printerPort))
            {
                var errorMsg = $"Cannot construct printer URL: printerIp='{printerIp}', printerPort='{printerPort}'";
                Console.WriteLine($"[Print-Images] ERROR: {errorMsg}");
                return Results.BadRequest(errorMsg);
            }

            var eposUrl = $"{baseUrl}/cgi-bin/epos/service.cgi";
            
            // Final validation - ensure URL is valid
            if (!Uri.TryCreate(eposUrl, UriKind.Absolute, out var validatedUri))
            {
                var errorMsg = $"Invalid printer URL constructed: {eposUrl}";
                Console.WriteLine($"[Print-Images] ERROR: {errorMsg}");
                return Results.BadRequest(errorMsg);
            }

            Console.WriteLine($"[Print-Images] POSTing to eposUrl={eposUrl}");
            var response = await eposClient.PostAsync(eposUrl, content);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorText = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[Print-Images] Error: {response.StatusCode} - {errorText}");
                return Results.Problem($"Failed to send image to printer: {response.StatusCode} - {errorText}");
            }
            
            Console.WriteLine($"[Print-Images] Success: {response.StatusCode}");
        }

        return Results.Ok(new { 
            message = $"Images printed successfully to {printerIp}:{printerPort}", 
            pages = pageCount,
            printerIp,
            printerPort,
            deviceId
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error printing images: {ex.Message}");
    }
});

app.Run();
