// Infrastructure_Scrapper/DAL/ServiceDbContext.cs

using Domain_Scrapper.ValueObject;
using Infrastructure_Scrapper.DAL.LinkConfiguration;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.DAL
{
    public class ServiceDbContext : DbContext
    {
        public DbSet<DefaultLink> DefaultReferenceLinks { get; set; }
        public DbSet<CaseLink> CaseReferenceLinks { get; set; }
        public DbSet<CPULink> CpuReferenceLinks { get; set; }
        public DbSet<GPULink> GpuReferenceLinks { get; set; }
        public DbSet<MotherboardLink> MotherboardReferenceLinks { get; set; }
        public DbSet<PcCoolingLink> PcCoolingSystemReferenceLinks { get; set; }
        public DbSet<PSULink> PsuReferenceLinks { get; set; }
        public DbSet<RAMLink> RamReferenceLinks { get; set; }
        public DbSet<StorageDeviceLink> StorageDeviceReferenceLinks { get; set; }
        public DbSet<Setting> Settings { get; set; }
        public ServiceDbContext(DbContextOptions<ServiceDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new DefaultReferenceLinkConfiguration());
            modelBuilder.ApplyConfiguration(new ReferenceLinksForCaseConfiguration());
            modelBuilder.ApplyConfiguration(new ReferenceLinksForCpuConfiguration());
            modelBuilder.ApplyConfiguration(new ReferenceLinksForGpuConfiguration());
            modelBuilder.ApplyConfiguration(new ReferenceLinksForMotherboardConfiguration());
            modelBuilder.ApplyConfiguration(new ReferenceLinksForPcCoolingSystemConfiguration());
            modelBuilder.ApplyConfiguration(new ReferenceLinksForPsuConfiguration());
            modelBuilder.ApplyConfiguration(new ReferenceLinksForRamConfiguration());
            modelBuilder.ApplyConfiguration(new ReferenceLinksForStorageDeviceConfiguration());
            modelBuilder.ApplyConfiguration(new SettingConfiguration());
        }
    }
}