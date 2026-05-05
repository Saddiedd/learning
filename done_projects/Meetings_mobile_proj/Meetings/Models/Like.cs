using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Meetings.Models
{
    [Table("Likes")]
    public class Like
    {
        [PrimaryKey, AutoIncrement]
        public int ID { get; set; }

        [NotNull]
        public int FromUserID { get; set; } // Кто лайкнул

        [NotNull]
        public int ToUserID { get; set; } // Кого лайкнули

        public bool IsMatch { get; set; } = false; // Взаимная симпатия
        public DateTime LikedAt { get; set; } = DateTime.Now;
    }
}
