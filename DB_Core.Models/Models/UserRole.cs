using DB_Core.Attributes;
using DB_Core.Models;
using System;

namespace DB_Core.Models.Models
{
    [Table("UserRoles")]
    public class UserRole : BaseEntity
    {
        [Key(generationStrategy: IdGenerationStrategy.AutoIncrement)]
        public int Id { get; set; }
        
        [Column("user_id")]
        public int UserId { get; set; }
        
        [Column("role_id")]
        public int RoleId { get; set; }
        
        [Column("assigned_by")]
        public int AssignedBy { get; set; }
        
        [Column("assigned_at")]
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
        
        [Column("expires_at")]
        public DateTime? ExpiresAt { get; set; }
        
        [Column("is_active")]
        public bool IsActive { get; set; } = true;
        
        // Navigation properties (not mapped to database columns)
        public User User { get; set; }
        public Role Role { get; set; }
        public User AssignedByUser { get; set; }
    }
}