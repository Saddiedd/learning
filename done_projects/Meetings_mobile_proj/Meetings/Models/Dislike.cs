using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Meetings.Models
{
    [Table("Dislikes")]
    public class Dislike
    {
        [PrimaryKey, AutoIncrement]
        public int ID { get; set; }

        [NotNull]
        public int FromUserID { get; set; } // Кто отклонил

        [NotNull]
        public int ToUserID { get; set; } // Кого отклонили

        public DateTime DislikedAt { get; set; } = DateTime.Now;
    }
}
