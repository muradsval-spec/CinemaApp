using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.DAL
{
    public class Ticket
    {
        public int Id { get; set; }
        public int SessionId { get; set; }
        public int Row { get; set; }
        public int Seat { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime SoldAt { get; set; }
    }
}
