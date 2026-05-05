using SQLite;

[Table("bookings")]
public class Booking
{
    [PrimaryKey, AutoIncrement]
    public int ID { get; set; }

    [NotNull]
    public int PerformanceID { get; set; }

    [NotNull]
    public int SeatID { get; set; }

    [NotNull]
    public string CustomerName { get; set; }

    public string CustomerPhone { get; set; }
    public string CustomerEmail { get; set; }

    [NotNull]
    public DateTime BookingDate { get; set; } = DateTime.Now;

    public decimal TotalPrice { get; set; }
    public bool IsConfirmed { get; set; } = false;
    public string Status { get; set; } = "Active";

    // ДОБАВИТЬ это свойство
    [Ignore]
    public bool IsActive => Status == "Active" || Status == "Confirmed";
}