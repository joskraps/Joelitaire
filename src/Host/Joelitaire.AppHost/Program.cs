var builder = DistributedApplication.CreateBuilder(args);
LocalConfiguration.AddLocalSettings(builder.Configuration);
var tlsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Joelitaire", "https");
AppHostConfiguration.Configure(builder, tlsDirectory);
builder.Build().Run();
