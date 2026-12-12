using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Foundations.Persistence;

public abstract class FoundationDbContext(DbContextOptions options) : DbContext(options);
