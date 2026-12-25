using BOMComparisson.Services;
using Serilog;

var logPath = Path.Combine("C:", "BOMComp", "LOG", "log-.txt");

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.File(logPath, rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();
    builder.Services.AddRazorPages();
    builder.Services.AddControllers().AddNewtonsoftJson();
    builder.Services.AddScoped<ExcelProcessorService>();
    builder.Services.AddScoped<BomComparisonService>();

    var app = builder.Build();
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error");
        app.UseHsts();
    }
    app.UseSerilogRequestLogging();

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseRouting();
    app.UseAuthorization();
    app.MapRazorPages();
    app.MapControllers();

    Log.Information("Aplikasi web dimulai...");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Aplikasi gagal untuk dimulai.");
}
finally
{
    Log.CloseAndFlush();
}
