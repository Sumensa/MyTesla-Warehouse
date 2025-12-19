using DB_Core.Attributes;
using DB_Core.Models;
using System.Collections.Generic;

namespace DB_Core.Models.Models
{
    [Table("Permissions")]
    public class Permission : BaseEntity
    {
        [Key(generationStrategy: IdGenerationStrategy.AutoIncrement)]
        public int Id { get; set; }
        
        [Column("permission_name")]
        public string Name { get; set; }
        
        [Column("description")]
        public string Description { get; set; }
        
        [Column("resource")]
        public string Resource { get; set; }
        
        [Column("action")]
        public string Action { get; set; }
        
        [Column("is_system_permission")]
        public bool IsSystemPermission { get; set; } = false;
        
        // Navigation properties (not mapped to database columns)
        public List<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    }
}