using System.Data;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Data;
using WadHasabo.RealEstate.Models;
namespace WadHasabo.RealEstate.Services;
public class DealService(AppDbContext db){public async Task Complete(int id,string? user){await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);var deal=await db.Deals.FindAsync(id)??throw new KeyNotFoundException();var property=await db.Properties.FirstAsync(x=>x.Id==deal.PropertyId);if(deal.Status!=DealStatus.Pending||property.Status!=PropertyState.Available)throw new InvalidOperationException("الصفقة أو العقار غير متاح");if(await db.Deals.AnyAsync(x=>x.PropertyId==property.Id&&x.Status==DealStatus.Completed))throw new InvalidOperationException("توجد صفقة مكتملة لهذا العقار");var old=property.Status;property.Status=deal.Kind==ListingKind.Sale?PropertyState.Sold:PropertyState.Rented;deal.Status=DealStatus.Completed;deal.CompletedAt=DateTime.UtcNow;db.PropertyStatusHistories.Add(new(){PropertyId=property.Id,From=old,To=property.Status});db.AuditLogs.Add(new(){UserId=user,Action="CompleteDeal",Entity="Deal",EntityId=id});await db.SaveChangesAsync();await tx.CommitAsync();}}
