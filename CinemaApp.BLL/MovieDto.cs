using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.BLL
{
    public class MovieDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public int AgeLimit { get; set; }
    }
}
