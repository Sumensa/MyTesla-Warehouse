using DB_Core.Attributes;
using DB_Core.Models;
using System.Collections.Generic;

namespace DB_Core.Models.Models
{
    [Table("Roles")]
    public class Role : BaseEntity
    {
        [Key(generationStrategy: IdGenerationStrategy.AutoIncrement)]
        public int Id { get; set; }
        
        [Column("role_name")]
        public string Name { get; set; }
        
        [Column("description")]
        public string Description { get; set; }
        
        [Column("is_system_role")]
        public bool IsSystemRole { get; set; } = false;
        
        [Column("is_active")]
        public bool IsActive { get; set; } = true;
        
        // Navigation properties (not mapped to database columns)
        public List<UserRole> UserRoles { get; set; } = new List<UserRole>();
        public List<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    }
}