using DB_Core.Attributes;
using DB_Core.Models;
using System;

namespace DB_Core.Models.Models
{
    [Table("RolePermissions")]
    public class RolePermission : BaseEntity
    {
        [Key(generationStrategy: IdGenerationStrategy.AutoIncrement)]
        public int Id { get; set; }
        
        [Column("role_id")]
        public int RoleId { get; set; }
        
        [Column("permission_id")]
        public int PermissionId { get; set; }
        
        [Column("granted_by")]
        public int GrantedBy { get; set; }
        
        [Column("granted_at")]
        public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
        
        [Column("is_active")]
        public bool IsActive { get; set; } = true;
        
        // Navigation properties (not mapped to database columns)
        public Role Role { get; set; }
        public Permission Permission { get; set; }
        public User GrantedByUser { get; set; }
    }
}