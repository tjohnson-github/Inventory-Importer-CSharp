using EmailImporter;

var builder = Host.CreateApplicationBuilder(args);
IConfiguration configuration = builder.Configuration;
builder.Services.AddOptions<AppSettings>().BindConfiguration("AppSettings");
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
