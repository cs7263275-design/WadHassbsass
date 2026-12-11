using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
namespace WadHasabo.RealEstate.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(120)]
    public string DisplayName { get; set; } = "";

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    // الشركة التي ينتمي إليها المستخدم
    public int? CompanyId { get; set; }

    // العلاقة مع الشركة
    public Company? Company { get; set; }
}
public class Company
{
    public int Id { get; set; }

    [Required, MaxLength(160)]
    public string Name { get; set; } = "";

    [Required, MaxLength(80)]
    public string Slug { get; set; } = "";

    [EmailAddress, MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [MaxLength(500)]
    public string? LogoUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // المستخدمون التابعون للشركة
    public ICollection<ApplicationUser> Users { get; set; }
        = new List<ApplicationUser>();
    public ICollection<Property> Properties { get; set; }
    = new List<Property>();
}
public enum ListingKind {Sale=1,Rent=2}
public enum PropertyState {Available=1,Reserved=2,Sold=3,Rented=4,Unavailable=5}
public class Property {
 public int Id {get;set;}
    public int? CompanyId { get; set; }

    public Company? Company { get; set; }
    [Required,MaxLength(180)] public string Title {get;set;}=""; [MaxLength(5000)] public string Description {get;set;}="";
 [Required,MaxLength(60)] public string Type {get;set;}="منزل"; public ListingKind ListingKind {get;set;}=ListingKind.Sale;
 [Range(1,1000000000000)] public decimal Price {get;set;} [MaxLength(8)] public string Currency {get;set;}="SDG";
 [Required,MaxLength(80)] public string State {get;set;}=""; [Required,MaxLength(80)] public string City {get;set;}=""; [MaxLength(80)] public string Neighborhood {get;set;}=""; [MaxLength(250)] public string Address {get;set;}="";
 [Range(1,100000000)] public double Area {get;set;} [Range(0,1000)] public int Bedrooms {get;set;} [Range(0,1000)] public int Bathrooms {get;set;} [Range(0,500)] public int Floors {get;set;}
 public PropertyState Status {get;set;}=PropertyState.Available; public string? AgentId {get;set;} public ApplicationUser? Agent {get;set;}
 public DateTime CreatedAt {get;set;}=DateTime.UtcNow; public DateTime UpdatedAt {get;set;}=DateTime.UtcNow;
 public bool IsDeleted {get;set;} public bool IsFeatured {get;set;} public double? Latitude {get;set;} public double? Longitude {get;set;}
 [MaxLength(300)] public string? VirtualTourUrl {get;set;} public List<PropertyImage> Images {get;set;}=new(); public List<PropertyVideo> Videos {get;set;}=new();
 public string Reference => $"WH-{Id:000000}";
}
public class PropertyImage {public int Id {get;set;} public int PropertyId {get;set;} public Property Property {get;set;}=null!; [MaxLength(300)] public string Path {get;set;}=""; public bool IsPrimary {get;set;} public int SortOrder {get;set;} }
public class PropertyVideo {public int Id {get;set;} public int PropertyId {get;set;} public Property Property {get;set;}=null!; [MaxLength(400)] public string Url {get;set;}="";}
public class Favorite {public int Id {get;set;} public int PropertyId {get;set;} public Property Property {get;set;}=null!; public string UserId {get;set;}="";}
public class Inquiry {public int Id {get;set;} public int PropertyId {get;set;} public Property Property {get;set;}=null!; public string UserId {get;set;}=""; [Required,MaxLength(2000)] public string Message {get;set;}=""; public bool IsRead {get;set;} public DateTime CreatedAt {get;set;}=DateTime.UtcNow;}
public enum AppointmentStatus {New,Reviewing,Confirmed,Completed,Cancelled}
public class ViewingAppointment {public int Id {get;set;} public int PropertyId {get;set;} public Property Property {get;set;}=null!; public string UserId {get;set;}=""; public string? AgentId {get;set;} public DateTime StartsAt {get;set;} public DateTime EndsAt {get;set;} public AppointmentStatus Status {get;set;} public DateTime CreatedAt {get;set;}=DateTime.UtcNow;}
public enum DealStatus {Pending,Completed,Cancelled}
public class Deal {public int Id {get;set;} public int PropertyId {get;set;} public Property Property {get;set;}=null!; public string CustomerId {get;set;}=""; public string? AgentId {get;set;} public ListingKind Kind {get;set;} public DealStatus Status {get;set;} public decimal Amount {get;set;} public decimal Commission {get;set;} public DateTime CreatedAt {get;set;}=DateTime.UtcNow; public DateTime? CompletedAt {get;set;} }
public class PropertyDocument {public int Id {get;set;} public int PropertyId {get;set;} public Property Property {get;set;}=null!; public string FilePath {get;set;}=""; public string OriginalName {get;set;}=""; public string ContentType {get;set;}=""; public DateTime UploadedAt {get;set;}=DateTime.UtcNow;}
public class Notification {public int Id {get;set;} public string UserId {get;set;}=""; public string Text {get;set;}=""; public bool Read {get;set;} public DateTime CreatedAt {get;set;}=DateTime.UtcNow;}
public class AuditLog {public long Id {get;set;} public string? UserId {get;set;} public string Action {get;set;}=""; public string Entity {get;set;}=""; public int EntityId {get;set;} public DateTime At {get;set;}=DateTime.UtcNow;}
public class PropertyStatusHistory {public int Id {get;set;} public int PropertyId {get;set;} public PropertyState From {get;set;} public PropertyState To {get;set;} public DateTime At {get;set;}=DateTime.UtcNow;}
public class Review {public int Id {get;set;} public int PropertyId {get;set;} public string UserId {get;set;}=""; [Range(1,5)] public int Rating {get;set;} [MaxLength(1500)] public string Comment {get;set;}=""; public bool Approved {get;set;} }
