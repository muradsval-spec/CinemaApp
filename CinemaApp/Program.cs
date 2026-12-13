using System.Text;
using CinemaApp.BLL;
using CinemaApp.DAL;


namespace CinemaApp.ConsoleUI;

internal class Program
{
    private static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        //StorageType storage = StorageType.File;
        var storage = StorageType.File;

        var movieService = new MovieService(storage);
        var sessionService = new SessionService(storage);
        var ticketService = new TicketService(storage);
        var reportService = new ReportService(storage);


        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=========== KİNOTEATR KASSASI ===========");
            Console.WriteLine("1. Filmlər");
            Console.WriteLine("2. Seanslar");
            Console.WriteLine("3. Bilet kassası");
            Console.WriteLine("4. Hesabatlar");
            Console.WriteLine("0. Çıxış");

            int choice = ReadInt("Seçim: ");

            switch (choice)
            {
                case 1:
                    MoviesMenu(movieService);
                    break;
                case 2:
                    SessionsMenu(sessionService, movieService);
                    break;
                case 3:
                    CashierMenu(ticketService, sessionService, movieService);
                    break;
                case 4:
                    ReportsMenu(reportService);
                    break;
                case 0:
                    return;
                default:
                    Console.WriteLine("Yanlış seçim.");
                    break;
            }
        }
    }

    private static void MoviesMenu(MovieService movieService)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("----- FİLMLƏR -----");
            Console.WriteLine("1. Siyahı");
            Console.WriteLine("2. Əlavə et");
            Console.WriteLine("3. Yenilə");
            Console.WriteLine("4. Sil");
            Console.WriteLine("5. Axtar");
            Console.WriteLine("0. Geri");

            int choice = ReadInt("Seçim: ");

            try
            {
                switch (choice)
                {
                    case 1:
                        PrintMovies(movieService.GetAll());
                        break;
                    case 2:
                        AddMovieFlow(movieService);
                        break;
                    case 3:
                        UpdateMovieFlow(movieService);
                        break;
                    case 4:
                        DeleteMovieFlow(movieService);
                        break;
                    case 5:
                        SearchMovieFlow(movieService);
                        break;
                    case 0:
                        return;
                    default:
                        Console.WriteLine("Yanlış seçim.");
                        break;
                }
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"Xəta: {ex.Message}");
            }
        }
    }

    private static void AddMovieFlow(MovieService movieService)
    {
        Console.WriteLine();
        Console.WriteLine("----- YENİ FİLM -----");
        string title = ReadNonEmptyString("Ad: ");
        string genre = ReadNonEmptyString("Janr: ");
        int duration = ReadInt("Müddət (dəqiqə): ");
        int ageLimit = ReadInt("Yaş həddi (0, 6, 12, 16, 18): ");

        var created = movieService.Add(title, genre, duration, ageLimit);
        Console.WriteLine($"Əlavə olundu: #{created.Id} {created.Title}");
    }

    private static void UpdateMovieFlow(MovieService movieService)
    {
        PrintMovies(movieService.GetAll());
        int id = ReadInt("Yenilənəcək film Id: ");

        var existing = movieService.GetById(id);
        if (existing is null)
        {
            Console.WriteLine($"{id} nömrəli film tapılmadı.");
            return;
        }

        Console.Write($"Yeni ad ({existing.Title}): ");
        string? titleInput = Console.ReadLine();
        string title = string.IsNullOrWhiteSpace(titleInput) ? existing.Title : titleInput;

        Console.Write($"Yeni janr ({existing.Genre}): ");
        string? genreInput = Console.ReadLine();
        string genre = string.IsNullOrWhiteSpace(genreInput) ? existing.Genre : genreInput;

        int duration = ReadInt($"Yeni müddət ({existing.DurationMinutes}): ");
        int ageLimit = ReadInt($"Yeni yaş həddi ({existing.AgeLimit}): ");

        movieService.Update(id, title, genre, duration, ageLimit);
        Console.WriteLine("Film yeniləndi.");
    }

    private static void DeleteMovieFlow(MovieService movieService)
    {
        PrintMovies(movieService.GetAll());
        int id = ReadInt("Silinəcək film Id: ");
        movieService.Delete(id);
        Console.WriteLine("Film silindi.");
    }

    private static void SearchMovieFlow(MovieService movieService)
    {
        Console.Write("Axtarış sözü: ");
        string query = Console.ReadLine() ?? string.Empty;
        PrintMovies(movieService.SearchByTitle(query));
    }

    private static void PrintMovies(List<MovieDto> movies)
    {
        Console.WriteLine();
        Console.WriteLine($"{"Id",3}  {"Ad",-18} {"Janr",-14} {"Müddət",-10} {"Yaş",-5}");
        foreach (var m in movies)
        {
            Console.WriteLine($"{m.Id,3}  {m.Title,-18} {m.Genre,-14} {m.DurationMinutes + " dəq",-10} {m.AgeLimit + "+",-5}");
        }
    }

    private static int ReadInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (int.TryParse(input, out int value))
                return value;

            Console.WriteLine("Tam rəqəm daxil edin.");
        }
    }

    private static string ReadNonEmptyString(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(input))
                return input.Trim();

            Console.WriteLine("Bu sahə boş ola bilməz.");
        }
    }
    private static void SessionsMenu(SessionService sessionService, MovieService movieService)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("----- SEANSLAR -----");
            Console.WriteLine("1. Siyahı (vaxta görə)");
            Console.WriteLine("2. Əlavə et");
            Console.WriteLine("3. Yenilə");
            Console.WriteLine("4. Sil");
            Console.WriteLine("5. Bugünkü seanslar");
            Console.WriteLine("0. Geri");

            int choice = ReadInt("Seçim: ");

            try
            {
                switch (choice)
                {
                    case 1:
                        PrintSessions(sessionService.GetAllOrderedByTime());
                        break;
                    case 2:
                        PrintMovies(movieService.GetAll());
                        int movieId = ReadInt("Film Id: ");
                        int hall = ReadInt("Zal (1-3): ");
                        DateTime startTime = ReadDateTime("Başlama (gg.aa.iiii ss:dd): ");
                        decimal price = ReadDecimal("Qiymət: ");
                        var created = sessionService.Add(movieId, hall, startTime, price);
                        Console.WriteLine($"Seans əlavə olundu: #{created.Id} {created.MovieTitle}");
                        break;
                    case 3:
                        PrintSessions(sessionService.GetAllOrderedByTime());
                        int updId = ReadInt("Yenilənəcək seans Id: ");
                        int updMovieId = ReadInt("Yeni Film Id: ");
                        int updHall = ReadInt("Yeni Zal (1-3): ");
                        DateTime updStart = ReadDateTime("Yeni başlama (gg.aa.iiii ss:dd): ");
                        decimal updPrice = ReadDecimal("Yeni qiymət: ");
                        sessionService.Update(updId, updMovieId, updHall, updStart, updPrice);
                        Console.WriteLine("Seans yeniləndi.");
                        break;
                    case 4:
                        PrintSessions(sessionService.GetAllOrderedByTime());
                        int delId = ReadInt("Silinəcək seans Id: ");
                        sessionService.Delete(delId);
                        Console.WriteLine("Seans silindi.");
                        break;
                    case 5:
                        PrintSessions(sessionService.GetTodaySessions());
                        break;
                    case 0:
                        return;
                    default:
                        Console.WriteLine("Yanlış seçim.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Xəta: {ex.Message}");
            }
        }
    }

    private static void CashierMenu(TicketService ticketService, SessionService sessionService, MovieService movieService)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("----- BİLET KASSASI -----");
            Console.WriteLine("1. Oturacaq xəritəsi");
            Console.WriteLine("2. Bilet sat");
            Console.WriteLine("3. Bileti qaytar");
            Console.WriteLine("4. Seansın biletləri");
            Console.WriteLine("0. Geri");

            int choice = ReadInt("Seçim: ");

            try
            {
                switch (choice)
                {
                    case 1:
                        PrintSessions(sessionService.GetAllOrderedByTime());
                        int mapSessionId = ReadInt("Seans Id: ");
                        PrintSeatMap(ticketService, sessionService, mapSessionId);
                        break;
                    case 2:
                        PrintSessions(sessionService.GetAllOrderedByTime());
                        int sellSessionId = ReadInt("Seans Id: ");
                        PrintSeatMap(ticketService, sessionService, sellSessionId);
                        int row = ReadInt("Sıra (1-5): ");
                        int seat = ReadInt("Yer (1-8): ");
                        string customerName = ReadNonEmptyString("Müştərinin adı: ");
                        int age = ReadInt("Müştərinin yaşı: ");
                        var ticket = ticketService.SellTicket(sellSessionId, row, seat, customerName, age);
                        Console.WriteLine($"Bilet satıldı: #{ticket.Id} | Sıra {ticket.Row}, Yer {ticket.Seat} | {ticket.Price:0.00} AZN");
                        break;
                    case 3:
                        int refundId = ReadInt("Bilet Id: ");
                        Console.Write("Qaytarılsın? (b/x): ");
                        string confirm = (Console.ReadLine() ?? string.Empty).Trim().ToLower();
                        if (confirm == "b")
                        {
                            ticketService.RefundTicket(refundId);
                            Console.WriteLine("Bilet qaytarıldı.");
                        }
                        break;
                    case 4:
                        int listSessionId = ReadInt("Seans Id: ");
                        var tickets = ticketService.GetBySessionId(listSessionId);
                        foreach (var t in tickets)
                        {
                            Console.WriteLine($"#{t.Id} | Sıra {t.Row}, Yer {t.Seat} | {t.CustomerName} | {t.Price:0.00} AZN");
                        }
                        break;
                    case 0:
                        return;
                    default:
                        Console.WriteLine("Yanlış seçim.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Xəta: {ex.Message}");
            }
        }
    }

    private static void ReportsMenu(ReportService reportService)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("----- HESABATLAR -----");
            Console.WriteLine("1. Film üzrə gəlir");
            Console.WriteLine("2. Seans doluluğu");
            Console.WriteLine("0. Geri");

            int choice = ReadInt("Seçim: ");

            switch (choice)
            {
                case 1:
                    var revenues = reportService.GetRevenueByMovie();
                    Console.WriteLine($"{"Film",-18} {"Bilet",6}  {"Gəlir",12}");
                    decimal sum = 0;
                    int count = 0;
                    foreach (var r in revenues)
                    {
                        Console.WriteLine($"{r.MovieTitle,-18} {r.TicketCount,6}  {r.TotalRevenue,9:0.00} AZN");
                        sum += r.TotalRevenue;
                        count += r.TicketCount;
                    }
                    Console.WriteLine("--------------------------------------");
                    Console.WriteLine($"{"CƏMİ",-18} {count,6}  {sum,9:0.00} AZN");
                    break;
                case 2:
                    var occupancies = reportService.GetSessionOccupancy();
                    foreach (var o in occupancies)
                    {
                        Console.WriteLine($"{o.MovieTitle,-18} {o.StartTime:HH:mm}  Zal {o.Hall}  {o.SoldCount}/{o.Capacity,2}  {o.OccupancyPercent,3}%");
                    }
                    break;
                case 0:
                    return;
                default:
                    Console.WriteLine("Yanlış seçim.");
                    break;
            }
        }
    }

    private static void PrintSessions(List<SessionDto> sessions)
    {
        Console.WriteLine($"{"Id",-3} {"Film",-18} {"Zal",3}  {"Vaxt",-18} {"Qiymət",7}   {"Yer",5}");
        foreach (var s in sessions)
        {
            Console.WriteLine($"{s.Id,-3} {s.MovieTitle,-18} {s.Hall,3}  {s.StartTime:dd.MM HH:mm}–{s.EndTime:HH:mm}  {s.Price,7:0.00}  {s.SoldCount,2}/40");
        }
    }

    private static void PrintSeatMap(TicketService ticketService, SessionService sessionService, int sessionId)
    {
        var session = sessionService.GetAllOrderedByTime().FirstOrDefault(s => s.Id == sessionId)
            ?? throw new ArgumentException($"{sessionId} nömrəli seans tapılmadı");

        var soldTickets = ticketService.GetBySessionId(sessionId);
        var taken = soldTickets.Select(t => (t.Row, t.Seat)).ToHashSet();

        Console.WriteLine();
        Console.WriteLine($"{session.MovieTitle} | Zal {session.Hall} | {session.StartTime:dd.MM.yyyy HH:mm} | {session.Price:0.00} AZN");
        Console.WriteLine("====== EKRAN ======");
        Console.WriteLine("     1  2  3  4  5  6  7  8");

        for (int r = 1; r <= 5; r++)
        {
            Console.Write($" {r}  ");
            for (int c = 1; c <= 8; c++)
            {
                Console.Write(taken.Contains((r, c)) ? "[X]" : "[ ]");
            }
            Console.WriteLine();
        }
        Console.WriteLine($"[ ] boş   [X] satılıb   Boş yer: {40 - taken.Count}");
    }

    private static DateTime ReadDateTime(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (DateTime.TryParseExact(input?.Trim(), "dd.MM.yyyy HH:mm",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out DateTime result))
            {
                return result;
            }
            Console.WriteLine("Tarixi gg.aa.iiii ss:dd formatında daxil edin (məs: 20.12.2026 18:30).");
        }
    }

    private static decimal ReadDecimal(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim().Replace(',', '.');
            if (decimal.TryParse(input, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out decimal result))
            {
                return result;
            }
            Console.WriteLine("Düzgün məbləğ daxil edin.");
        }
    }
}