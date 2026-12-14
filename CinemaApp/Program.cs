using System.Globalization;
using System.Text;
using CinemaApp.BLL;
using CinemaApp.DAL;
using Spectre.Console;

namespace CinemaApp.ConsoleUI;

internal class Program
{
    private static readonly StorageType CurrentStorage = StorageType.File;

    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        var movieService = new MovieService(CurrentStorage);
        var sessionService = new SessionService(CurrentStorage);
        var ticketService = new TicketService(CurrentStorage);
        var reportService = new ReportService(CurrentStorage);

        while (true)
        {
            RenderHeader(movieService, sessionService);

            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[bold cyan]ƏSAS MENYU[/] [grey](↑/↓ ox düymələri ilə seçin, Enter basın)[/]")
                    .PageSize(10)
                    .HighlightStyle(new Style(Color.Black, Color.Cyan1, Decoration.Bold))
                    .AddChoices(
                        "1. Filmlər",
                        "2. Seanslar",
                        "3. Bilet kassası",
                        "4. Hesabatlar",
                        "0. Çıxış"));

            if (choice.StartsWith("0."))
            {
                AnsiConsole.MarkupLine("[grey]Proqram bağlanır...[/]");
                break;
            }

            switch (choice[0])
            {
                case '1':
                    MoviesMenu(movieService);
                    break;
                case '2':
                    SessionsMenu(sessionService, movieService);
                    break;
                case '3':
                    TicketsMenu(ticketService, sessionService);
                    break;
                case '4':
                    ReportsMenu(reportService);
                    break;
            }
        }
    }

    private static void RenderHeader(MovieService movieService, SessionService sessionService)
    {
        AnsiConsole.Clear();

        var figlet = new FigletText("CINEMA APP")
            .Centered()
            .Color(Color.DeepSkyBlue1);

        AnsiConsole.Write(figlet);

        int movieCount = movieService.GetAll().Count;
        int sessionCount = sessionService.GetAllOrderedByTime().Count;

        var statusMarkup =
            $"[bold white]KİNOTEATR BİLET KASSASI[/]  [grey]•[/]  " +
            $"[cyan]Storage:[/] [yellow]{CurrentStorage}[/]  [grey]•[/]  " +
            $"[cyan]Filmlər:[/] [green]{movieCount}[/]  [grey]•[/]  " +
            $"[cyan]Seanslar:[/] [green]{sessionCount}[/]";

        var banner = new Panel(Align.Center(new Markup(statusMarkup)))
            .RoundedBorder()
            .BorderColor(Color.DeepSkyBlue1)
            .Expand();

        AnsiConsole.Write(banner);
        AnsiConsole.WriteLine();
    }

    // ==================== 1. FİLMLƏR ====================
    private static void MoviesMenu(MovieService movieService)
    {
        while (true)
        {
            AnsiConsole.WriteLine();
            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[bold yellow]🎬 FİLMLƏR MENYUSU[/]")
                    .HighlightStyle(new Style(Color.Black, Color.Yellow, Decoration.Bold))
                    .AddChoices(
                        "1. Siyahı",
                        "2. Əlavə et",
                        "3. Yenilə",
                        "4. Sil",
                        "5. Axtar",
                        "0. Geri"));

            if (choice.StartsWith("0.")) return;

            try
            {
                switch (choice[0])
                {
                    case '1':
                        PrintMoviesTable(movieService.GetAll(), "BÜTÜN FİLMLƏR");
                        break;

                    case '2':
                        AnsiConsole.Write(new Rule("[yellow]YENİ FİLM ƏLAVƏ ET[/]").LeftJustified());
                        string title = ReadText("Ad");
                        string genre = ReadText("Janr");
                        int duration = ReadInt("Müddət (dəqiqə)");
                        int ageLimit = ReadInt("Yaş həddi (0, 6, 12, 16, 18)");

                        var created = movieService.Add(title, genre, duration, ageLimit);
                        ShowSuccess($"Film əlavə olundu: #{created.Id} {created.Title}");
                        break;

                    case '3':
                        PrintMoviesTable(movieService.GetAll(), "YENİLƏNƏCƏK FİLMİ SEÇİN");
                        int updId = ReadInt("Yenilənəcək film Id");
                        string updTitle = ReadText("Yeni ad");
                        string updGenre = ReadText("Yeni janr");
                        int updDuration = ReadInt("Yeni müddət (dəqiqə)");
                        int updAge = ReadInt("Yeni yaş həddi (0, 6, 12, 16, 18)");

                        movieService.Update(updId, updTitle, updGenre, updDuration, updAge);
                        ShowSuccess("Film məlumatları yeniləndi.");
                        break;

                    case '4':
                        PrintMoviesTable(movieService.GetAll(), "SİLİNƏCƏK FİLMİ SEÇİN");
                        int delId = ReadInt("Silinəcək film Id");
                        movieService.Delete(delId);
                        ShowSuccess("Film silindi.");
                        break;

                    case '5':
                        string keyword = ReadText("Axtarış sözü");
                        var found = movieService.SearchByTitle(keyword);
                        PrintMoviesTable(found, $"AXTARIŞ NƏTİCƏSİ: \"{keyword}\"");
                        break;
                }
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }
    }

    // ==================== 2. SEANSLAR ====================
    private static void SessionsMenu(SessionService sessionService, MovieService movieService)
    {
        while (true)
        {
            AnsiConsole.WriteLine();
            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[bold aqua]🕒 SEANSLAR MENYUSU[/]")
                    .HighlightStyle(new Style(Color.Black, Color.Aqua, Decoration.Bold))
                    .AddChoices(
                        "1. Siyahı (vaxta görə)",
                        "2. Əlavə et",
                        "3. Yenilə",
                        "4. Sil",
                        "5. Bugünkü seanslar",
                        "0. Geri"));

            if (choice.StartsWith("0.")) return;

            try
            {
                switch (choice[0])
                {
                    case '1':
                        PrintSessionsTable(sessionService.GetAllOrderedByTime(), "BÜTÜN SEANSLAR (VAXTA GÖRƏ)");
                        break;

                    case '2':
                        PrintMoviesTable(movieService.GetAll(), "MÖVCUD FİLMLƏR");
                        int movieId = ReadInt("Film Id");
                        int hall = ReadInt("Zal (1-3)");
                        DateTime startTime = ReadDateTime("Başlama (gg.aa.iiii ss:dd)");
                        decimal price = ReadDecimal("Qiymət (AZN)");

                        var created = sessionService.Add(movieId, hall, startTime, price);
                        ShowSuccess($"Seans əlavə olundu: #{created.Id} {created.MovieTitle}");
                        break;

                    case '3':
                        PrintSessionsTable(sessionService.GetAllOrderedByTime(), "YENİLƏNƏCƏK SEANSI SEÇİN");
                        int updId = ReadInt("Yenilənəcək seans Id");
                        int updMovieId = ReadInt("Yeni Film Id");
                        int updHall = ReadInt("Yeni Zal (1-3)");
                        DateTime updStart = ReadDateTime("Yeni başlama (gg.aa.iiii ss:dd)");
                        decimal updPrice = ReadDecimal("Yeni qiymət (AZN)");

                        sessionService.Update(updId, updMovieId, updHall, updStart, updPrice);
                        ShowSuccess("Seans yeniləndi.");
                        break;

                    case '4':
                        PrintSessionsTable(sessionService.GetAllOrderedByTime(), "SİLİNƏCƏK SEANSI SEÇİN");
                        int delId = ReadInt("Silinəcək seans Id");
                        sessionService.Delete(delId);
                        ShowSuccess("Seans silindi.");
                        break;

                    case '5':
                        PrintSessionsTable(sessionService.GetTodaySessions(), "BUGÜNKÜ SEANSLAR");
                        break;
                }
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }
    }

    // ==================== 3. BİLET KASSASI ====================
    private static void TicketsMenu(TicketService ticketService, SessionService sessionService)
    {
        while (true)
        {
            AnsiConsole.WriteLine();
            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[bold springgreen2]🎟️ BİLET KASSASI[/]")
                    .HighlightStyle(new Style(Color.Black, Color.SpringGreen2, Decoration.Bold))
                    .AddChoices(
                        "1. Oturacaq xəritəsi",
                        "2. Bilet sat",
                        "3. Bileti qaytar",
                        "4. Seansın biletləri",
                        "0. Geri"));

            if (choice.StartsWith("0.")) return;

            try
            {
                switch (choice[0])
                {
                    case '1':
                        {
                            var sessions = sessionService.GetAllOrderedByTime();
                            PrintSessionsTable(sessions, "SEANS SEÇİN");
                            int sessionId = ReadInt("Seans Id");
                            var session = sessions.FirstOrDefault(s => s.Id == sessionId)
                                ?? throw new Exception("Seans tapılmadı.");
                            PrintSeatMap(session, ticketService.GetBySessionId(sessionId));
                            break;
                        }

                    case '2':
                        {
                            var sessions = sessionService.GetAllOrderedByTime();
                            PrintSessionsTable(sessions, "BİLET SATIŞI — SEANS SEÇİN");
                            int sessionId = ReadInt("Seans Id");
                            var session = sessions.FirstOrDefault(s => s.Id == sessionId)
                                ?? throw new Exception("Seans tapılmadı.");

                            PrintSeatMap(session, ticketService.GetBySessionId(sessionId));

                            int row = ReadInt("Sıra (1-5)");
                            int seat = ReadInt("Yer (1-8)");
                            string customer = ReadText("Müştərinin adı");
                            int age = ReadInt("Müştərinin yaşı");

                            var ticket = ticketService.SellTicket(sessionId, row, seat, customer, age);
                            ShowSuccess(
                                $"Bilet satıldı: #{ticket.Id} │ {session.MovieTitle} │ Sıra {ticket.Row}, Yer {ticket.Seat} │ {ticket.CustomerName} │ {ticket.Price:0.00} AZN");
                            break;
                        }

                    case '3':
                        {
                            var sessions = sessionService.GetAllOrderedByTime();
                            PrintSessionsTable(sessions, "SEANS SEÇİN");
                            int sessionId = ReadInt("Seans Id");
                            var tickets = ticketService.GetBySessionId(sessionId);
                            PrintTicketsTable(tickets, $"SEANS #{sessionId} BİLETLƏRİ");
                            if (tickets.Count == 0) break;

                            int ticketId = ReadInt("Qaytarılacaq bilet Id");
                            ticketService.RefundTicket(ticketId);
                            ShowSuccess($"Bilet #{ticketId} qaytarıldı və oturacaq azad edildi.");
                            break;
                        }

                    case '4':
                        {
                            var sessions = sessionService.GetAllOrderedByTime();
                            PrintSessionsTable(sessions, "SEANS SEÇİN");
                            int sessionId = ReadInt("Seans Id");
                            var tickets = ticketService.GetBySessionId(sessionId);
                            PrintTicketsTable(tickets, $"SEANS #{sessionId} ÜZRƏ SATILMIŞ BİLETLƏR");
                            break;
                        }
                }
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }
    }

    // ==================== 4. HESABATLAR ====================
    private static void ReportsMenu(ReportService reportService)
    {
        while (true)
        {
            AnsiConsole.WriteLine();
            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[bold mediumpurple1]📊 HESABATLAR[/]")
                    .HighlightStyle(new Style(Color.Black, Color.MediumPurple1, Decoration.Bold))
                    .AddChoices(
                        "1. Film üzrə gəlir",
                        "2. Seans doluluğu",
                        "0. Geri"));

            if (choice.StartsWith("0.")) return;

            switch (choice[0])
            {
                case '1':
                    {
                        var items = reportService.GetRevenueByMovie();
                        var table = new Table()
                            .Border(TableBorder.Rounded)
                            .BorderColor(Color.MediumPurple1)
                            .Title("[bold mediumpurple1]FİLM ÜZRƏ GƏLİR HESABATI[/]");

                        table.AddColumn("[bold]Film[/]");
                        table.AddColumn(new TableColumn("[bold]Bilet[/]").RightAligned());
                        table.AddColumn(new TableColumn("[bold]Gəlir[/]").RightAligned());

                        int totalTickets = 0;
                        decimal totalRevenue = 0;

                        foreach (var item in items)
                        {
                            totalTickets += item.TicketCount;
                            totalRevenue += item.TotalRevenue;
                            table.AddRow(
                                Markup.Escape(item.MovieTitle),
                                $"[cyan]{item.TicketCount}[/]",
                                $"[green]{item.TotalRevenue:0.00} AZN[/]");
                        }

                        table.AddEmptyRow();
                        table.AddRow(
                            "[bold yellow]CƏMİ[/]",
                            $"[bold yellow]{totalTickets}[/]",
                            $"[bold green]{totalRevenue:0.00} AZN[/]");

                        AnsiConsole.Write(table);

                        if (items.Count > 0)
                        {
                            var chart = new BarChart()
                                .Width(60)
                                .Label("[bold cyan]Gəlir müqayisəsi (AZN)[/]")
                                .CenterLabel();

                            Color[] colors = [Color.DeepSkyBlue1, Color.SpringGreen2, Color.Yellow, Color.MediumPurple1, Color.Orange1];
                            for (int i = 0; i < items.Count; i++)
                            {
                                chart.AddItem(items[i].MovieTitle, (double)items[i].TotalRevenue, colors[i % colors.Length]);
                            }

                            AnsiConsole.Write(new Panel(chart).RoundedBorder().BorderColor(Color.Grey));
                        }
                        break;
                    }

                case '2':
                    {
                        var items = reportService.GetSessionOccupancy();
                        var table = new Table()
                            .Border(TableBorder.Rounded)
                            .BorderColor(Color.Aqua)
                            .Title("[bold aqua]SEANS DOLULUĞU HESABATI[/]");

                        table.AddColumn("[bold]Film[/]");
                        table.AddColumn("[bold]Vaxt[/]");
                        table.AddColumn("[bold]Zal[/]");
                        table.AddColumn(new TableColumn("[bold]Yer[/]").RightAligned());
                        table.AddColumn("[bold]Doluluq[/]");

                        foreach (var item in items)
                        {
                            string color = item.OccupancyPercent >= 70 ? "red" : item.OccupancyPercent >= 30 ? "yellow" : "green";
                            int filledBars = (int)Math.Round(item.OccupancyPercent / 10.0);
                            string bar = new string('█', filledBars) + new string('░', 10 - filledBars);

                            table.AddRow(
                                Markup.Escape(item.MovieTitle),
                                item.StartTime.ToString("dd.MM HH:mm"),
                                $"Zal {item.Hall}",
                                $"{item.SoldCount}/{item.Capacity}",
                                $"[{color}]{bar} {item.OccupancyPercent}%[/]");
                        }

                        AnsiConsole.Write(table);
                        break;
                    }
            }
        }
    }

    // ==================== VİZUAL KÖMƏKÇİLƏR ====================
    private static void PrintMoviesTable(List<MovieDto> movies, string header)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Yellow)
            .Title($"[bold yellow]{Markup.Escape(header)}[/]");

        table.AddColumn("[bold]Id[/]");
        table.AddColumn("[bold]Ad[/]");
        table.AddColumn("[bold]Janr[/]");
        table.AddColumn(new TableColumn("[bold]Müddət[/]").RightAligned());
        table.AddColumn(new TableColumn("[bold]Yaş həddi[/]").Centered());

        if (movies.Count == 0)
        {
            table.AddRow("-", "[grey]Məlumat yoxdur[/]", "-", "-", "-");
        }
        else
        {
            foreach (var m in movies)
            {
                string ageColor = m.AgeLimit >= 16 ? "red" : m.AgeLimit >= 12 ? "yellow" : "green";
                table.AddRow(
                    $"[cyan]{m.Id}[/]",
                    $"[bold]{Markup.Escape(m.Title)}[/]",
                    Markup.Escape(m.Genre),
                    $"{m.DurationMinutes} dəq",
                    $"[{ageColor}]{m.AgeLimit}+[/]");
            }
        }

        AnsiConsole.Write(table);
    }

    private static void PrintSessionsTable(List<SessionDto> sessions, string header)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Aqua)
            .Title($"[bold aqua]{Markup.Escape(header)}[/]");

        table.AddColumn("[bold]Id[/]");
        table.AddColumn("[bold]Film[/]");
        table.AddColumn(new TableColumn("[bold]Zal[/]").Centered());
        table.AddColumn("[bold]Vaxt[/]");
        table.AddColumn(new TableColumn("[bold]Qiymət[/]").RightAligned());
        table.AddColumn(new TableColumn("[bold]Yer[/]").RightAligned());

        if (sessions.Count == 0)
        {
            table.AddRow("-", "[grey]Seans yoxdur[/]", "-", "-", "-", "-");
        }
        else
        {
            foreach (var s in sessions)
            {
                string timeRange = $"{s.StartTime:dd.MM HH:mm}–{s.EndTime:HH:mm}";
                string seatColor = s.SoldCount >= 40 ? "red" : "green";
                table.AddRow(
                    $"[cyan]{s.Id}[/]",
                    $"[bold]{Markup.Escape(s.MovieTitle)}[/]",
                    $"Zal {s.Hall}",
                    timeRange,
                    $"[yellow]{s.Price:0.00} AZN[/]",
                    $"[{seatColor}]{s.SoldCount}/{40}[/]");
            }
        }

        AnsiConsole.Write(table);
    }

    private static void PrintTicketsTable(List<TicketDto> tickets, string header)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.SpringGreen2)
            .Title($"[bold springgreen2]{Markup.Escape(header)}[/]");

        table.AddColumn("[bold]Id[/]");
        table.AddColumn("[bold]Sıra[/]");
        table.AddColumn("[bold]Yer[/]");
        table.AddColumn("[bold]Müştəri[/]");
        table.AddColumn("[bold]Satış vaxtı[/]");
        table.AddColumn(new TableColumn("[bold]Ödəniş[/]").RightAligned());

        if (tickets.Count == 0)
        {
            table.AddRow("-", "-", "-", "[grey]Bilet tapılmadı[/]", "-", "-");
        }
        else
        {
            foreach (var t in tickets)
            {
                table.AddRow(
                    $"[cyan]{t.Id}[/]",
                    t.Row.ToString(),
                    t.Seat.ToString(),
                    Markup.Escape(t.CustomerName),
                    t.SoldAt.ToString("dd.MM HH:mm"),
                    $"[green]{t.Price:0.00} AZN[/]");
            }
        }

        AnsiConsole.Write(table);
    }

    private static void PrintSeatMap(SessionDto session, List<TicketDto> tickets)
    {
        var taken = tickets.Select(t => (t.Row, t.Seat)).ToHashSet();

        var sb = new StringBuilder();
        sb.AppendLine($"[bold white]{Markup.Escape(session.MovieTitle)}[/]  [grey]│[/]  [aqua]Zal {session.Hall}[/]  [grey]│[/]  [yellow]{session.StartTime:dd.MM.yyyy HH:mm}[/]  [grey]│[/]  [green]{session.Price:0.00} AZN[/]");
        sb.AppendLine();
        sb.AppendLine("        [black on deepskyblue1]            E K R A N            [/]");
        sb.AppendLine();
        sb.AppendLine("         [grey]1   2   3   4   5   6   7   8[/]");

        for (int r = 1; r <= 5; r++)
        {
            sb.Append($"  [bold cyan]Sıra {r}[/] ");
            for (int c = 1; c <= 8; c++)
            {
                if (taken.Contains((r, c)))
                    sb.Append("[bold red][[X]][/] ");
                else
                    sb.Append("[bold springgreen2][[ ]][/] ");
            }
            sb.AppendLine();
        }

        int freeSeats = 40 - taken.Count;
        sb.AppendLine();
        sb.Append($"  [bold springgreen2][[ ]][/] Boş ([green]{freeSeats} yer[/])    [bold red][[X]][/] Satılıb ([red]{taken.Count} yer[/])");

        var panel = new Panel(new Markup(sb.ToString()))
            .Header($"[bold deepSkyBlue1] OTURACAQ XƏRİTƏSİ — Zal {session.Hall} [/]")
            .RoundedBorder()
            .BorderColor(Color.DeepSkyBlue1);

        AnsiConsole.Write(panel);
    }

    private static void ShowSuccess(string message)
    {
        var panel = new Panel(new Markup($"[bold springgreen2]✔ {Markup.Escape(message)}[/]"))
            .Header("[bold springgreen2] UĞURLU ƏMƏLİYYAT [/]")
            .RoundedBorder()
            .BorderColor(Color.SpringGreen2)
            .Expand();

        AnsiConsole.Write(panel);
    }

    private static void ShowError(string message)
    {
        var panel = new Panel(new Markup($"[bold red]✖ Xəta: {Markup.Escape(message)}[/]"))
            .Header("[bold red] XƏTA [/]")
            .RoundedBorder()
            .BorderColor(Color.Red)
            .Expand();

        AnsiConsole.Write(panel);
    }

    // ==================== INPUT OXUMA ====================
    private static string ReadText(string label)
    {
        while (true)
        {
            string val = AnsiConsole.Ask<string>($"[cyan]{Markup.Escape(label)}:[/] ").Trim();
            if (!string.IsNullOrWhiteSpace(val))
                return val;
            ShowError("Boş buraxmaq olmaz.");
        }
    }

    private static int ReadInt(string label)
    {
        while (true)
        {
            string raw = AnsiConsole.Ask<string>($"[cyan]{Markup.Escape(label)}:[/] ").Trim();
            if (int.TryParse(raw, out int value))
                return value;
            ShowError("Tam rəqəm daxil edin.");
        }
    }

    private static decimal ReadDecimal(string label)
    {
        while (true)
        {
            string raw = AnsiConsole.Ask<string>($"[cyan]{Markup.Escape(label)}:[/] ").Trim().Replace(',', '.');
            if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal value))
                return value;
            ShowError("Düzgün məbləğ daxil edin (məs: 8.50).");
        }
    }

    private static DateTime ReadDateTime(string label)
    {
        string[] formats = { "dd.MM.yyyy HH:mm", "d.M.yyyy HH:mm", "dd.MM.yyyy H:mm", "d.M.yyyy H:mm" };
        while (true)
        {
            string raw = AnsiConsole.Ask<string>($"[cyan]{Markup.Escape(label)}:[/] ").Trim();
            if (DateTime.TryParseExact(raw, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                return dt;
            ShowError("Tarix formatı: gg.aa.iiii ss:dd (məs: 20.12.2026 19:00).");
        }
    }
}