using EventTicket.Models;

namespace EventTicket.Data
{
    public static class SampleDataSeeder
    {
        public static void SeedDatabase(AppDbContext context)
        {
            try
            {
                // Only seed if database is empty
                if (context.VaiTro.Any() || context.SuKien.Any())
                    return;

                // Database already has data from SQL Server scripts
                // This seeder is a fallback only if tables are empty
                Console.WriteLine("Database already contains data. Skipping seed.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error checking database: {ex.Message}");
            }
        }
    }
}
