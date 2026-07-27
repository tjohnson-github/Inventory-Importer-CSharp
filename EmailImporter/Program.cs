using EmailImporter;
using CliWrap;

const string ServiceName = "Email Importer";

if (args is { Length: 1 })
{
    try
    {
        string executablePath =
            Path.Combine(AppContext.BaseDirectory, "EmailImporter.exe");

        if (args[0] is "/Install")
        {
            await Cli.Wrap("sc")
                .WithArguments(["create", ServiceName, $"binPath={executablePath}", "start=auto"])
                .ExecuteAsync();
        }
        else if (args[0] is "/Uninstall")
        {
            await Cli.Wrap("sc")
                .WithArguments(["stop", ServiceName])
                .ExecuteAsync();

            await Cli.Wrap("sc")
                .WithArguments(["delete", ServiceName])
                .ExecuteAsync();
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine(ex);
    }

    return;
}

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = ServiceName;
});
builder.Services.AddOptions<AppSettings>().BindConfiguration("AppSettings");
builder.Services.AddHostedService<Worker>();

IHost host = builder.Build();
host.Run();
