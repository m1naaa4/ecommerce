using FashionStore.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Design.Internal;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations.Design;
using Microsoft.EntityFrameworkCore.SqlServer.Design.Internal;
using Microsoft.Extensions.DependencyInjection;

if (args.Length != 1) throw new ArgumentException("Supply the migration name.");
var options = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=FashionStore;Trusted_Connection=True;TrustServerCertificate=True").Options;
using var db = new ApplicationDbContext(options);
var services = new ServiceCollection();
services.AddDbContextDesignTimeServices(db);
new SqlServerDesignTimeServices().ConfigureDesignTimeServices(services);
services.AddEntityFrameworkDesignTimeServices();
using var provider = services.BuildServiceProvider();
var scaffolder = provider.GetRequiredService<IMigrationsScaffolder>();
var migration = scaffolder.ScaffoldMigration(args[0], "FashionStore.Data");
var project = Path.GetFullPath("FashionStore.Data");
var result = scaffolder.Save(project, migration, Path.Combine(project, "Migrations"));
Console.WriteLine(result.MigrationFile);


