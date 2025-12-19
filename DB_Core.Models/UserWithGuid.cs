using DB_Core.Attributes;
using DB_Core.Models;
using System;

namespace DB_Core.Models.Models
{
    [Table("UsersWithGuid")]
    public class UserWithGuid : BaseEntity
    {
        [Key(generationStrategy: IdGenerationStrategy.Manual)] // 使用手动设置的GUID
        public Guid Id { get; set; }
        
        [Column("user_name")]
        public string Name { get; set; }
        
        [Column("email")]
        public string Email { get; set; }
    }
} 