using HMD_Cashflow.Models;
using Microsoft.EntityFrameworkCore;

namespace HMD_Cashflow.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<FieldMapping>  FieldMappings  { get; set; }
    public DbSet<AppConfig>     AppConfigs     { get; set; }
    public DbSet<FxRate>        FxRates        { get; set; }
    public DbSet<ScheduleSlot>  ScheduleSlots  { get; set; }
    public DbSet<EtlRunLog>     EtlRunLogs     { get; set; }
}
