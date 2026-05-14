using HMD_Cashflow.Data;
using HMD_Cashflow.Hubs;
using HMD_Cashflow.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(o =>
    o.Limits.MaxRequestBodySize = 200 * 1024 * 1024); // 200 MB

builder.Services.AddRazorPages();
builder.Services.AddSignalR();

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer")));

builder.Services.AddScoped<ExcelService>();
builder.Services.AddScoped<SqlBulkCopyService>();
builder.Services.AddScoped<ConfigService>();
builder.Services.AddScoped<FxRateService>();
builder.Services.AddSingleton<GraphApiService>();
builder.Services.AddSingleton<EtlStatusService>();
builder.Services.AddSingleton<EtlPipelineService>();
builder.Services.AddHostedService<ScheduledEtlService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapRazorPages();
app.MapHub<LogHub>("/loghub");

app.Run();
