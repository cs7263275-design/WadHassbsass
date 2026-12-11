using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Data;
using WadHasabo.RealEstate.Models;
namespace WadHasabo.RealEstate.Services;
public class PropertyService(AppDbContext db){public IQueryable<Property> Search(string? q,string? state,string? city,ListingKind? kind,decimal? min,decimal? max,string? type){var x=db.Properties.Include(p=>p.Images).AsNoTracking().AsQueryable();if(!string.IsNullOrWhiteSpace(q))x=x.Where(p=>p.Title.Contains(q));if(!string.IsNullOrWhiteSpace(state))x=x.Where(p=>p.State==state);if(!string.IsNullOrWhiteSpace(city))x=x.Where(p=>p.City==city);if(kind.HasValue)x=x.Where(p=>p.ListingKind==kind);if(min.HasValue)x=x.Where(p=>p.Price>=min);if(max.HasValue)x=x.Where(p=>p.Price<=max);if(!string.IsNullOrWhiteSpace(type))x=x.Where(p=>p.Type==type);return x;}
public async Task Archive(int id,string user){var p=await db.Properties.FindAsync(id)??throw new KeyNotFoundException();p.IsDeleted=true;await Log("Archive",id,user);}
public async Task Restore(int id,string user){var p=await db.Properties.IgnoreQueryFilters().FirstOrDefaultAsync(x=>x.Id==id)??throw new KeyNotFoundException();p.IsDeleted=false;await Log("Restore",id,user);}
public async Task Log(string action,int id,string? user){db.AuditLogs.Add(new AuditLog{Action=action,Entity="Property",EntityId=id,UserId=user});await db.SaveChangesAsync();}}
