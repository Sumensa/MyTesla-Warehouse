using DB_Core.Attributes;
using DB_Core.Models;
using System;
using System.Collections.Generic;

namespace DB_Core.Models.Models
{
    [Table("Users")]
    public class User : BaseEntity
    {
        [Key(generationStrategy: IdGenerationStrategy.AutoIncrement)] // 使用自增ID
        public int Id { get; set; }
        
        [Column("user_name")]
        public string Name { get; set; }
        
        [Column("email")]
        public string Email { get; set; }
        
        [Column("password_hash")]
        public string PasswordHash { get; set; }
        
        [Column("salt")]
        public string Salt { get; set; }
        
        [Column("is_active")]
        public bool IsActive { get; set; } = true;
        
        [Column("last_login")]
        public DateTime? LastLogin { get; set; }
        
        [Column("failed_login_attempts")]
        public int FailedLoginAttempts { get; set; } = 0;
        
        [Column("locked_until")]
        public DateTime? LockedUntil { get; set; }
        
        // Navigation properties (not mapped to database columns)
        public List<UserRole> UserRoles { get; set; } = new List<UserRole>();
    }
} 