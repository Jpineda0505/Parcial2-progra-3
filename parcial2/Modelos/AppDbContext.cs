using Microsoft.EntityFrameworkCore;
using parcial2.Modelos;

namespace parcial2.Modelos
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<Paciente> Pacientes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            modelBuilder.Entity<Paciente>(entity =>
            {
                entity.ToTable("pacientes_19328");
                entity.HasKey(p => p.IdPaciente);
            });
        }
    }
}
