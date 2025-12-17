namespace printer_helper_dotnet;

// Simple model for discovered printers used by Program.cs
public record DiscoveredPrinter(string IpAddress, int Port, string? Model);


