using Microsoft.EntityFrameworkCore;
using CourseSupport.Models;

namespace CourseSupport.Data;

public  class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Player> Players =>  Set<Player>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    
    public DbSet<TicketMessage> TicketMessages => Set<TicketMessage>();
}
