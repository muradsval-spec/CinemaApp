using CinemaApp.BLL;
using CinemaApp.DAL;
using Spectre.Console;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace CinemaApp.ConsoleUI;

internal class Program
{
    private static readonly StorageType CurrentStorage = StorageType.File;

    // Red Velvet & Gold Tema Rəngləri (24-bit RGB)
    private static readonly Color BgVelvet = new(62, 10, 20);        // #3E0A14 tünd məxməri qırmızı
    private static readonly Color BorderGold = new(218, 165, 32);    // Qızılı çərçivə
    private static readonly Color BorderCrimson = new(145, 25, 45);  // Tünd qırmızı çərçivə

    private static string _lastStatusMessage = "Sistem hazırdır. Xoş izləmələr!";   

    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        Console.Title = "CinemaApp.ConsoleUI - CinemaApp Ultra (v3.0) (Red Velvet Edition)";

        // Windows Terminal-ın öz fon rəngini daimi tünd qırmızı (#3E0A14) edir
        Console.Write("\u001b]11;#3E0A14\u0007\u001b]10;#FFF0DC\u0007");
        Console.CursorVisible = false;
        ConsoleMouse.Enable();


        var movieService = new MovieService(CurrentStorage);
        var sessionService = new SessionService(CurrentStorage);
        var ticketService = new TicketService(CurrentStorage);
        var reportService = new ReportService(CurrentStorage);

        try
        {
            string next = "F"; // Proqram birbaşa Filmlər ekranından açılacaq

            while (next != "EXIT")
            {
                if (next == "F")
                    next = RunMoviesMenu(movieService, sessionService);
                
                 else if (next == "S")
                            next = RunSessionsMenu(sessionService, movieService);
                else if (next == "H")
                            next = RunReportsMenu(reportService, movieService, sessionService);

                 else if (next == "K")
                {
                    RunInteractiveBoxOffice(movieService, sessionService, ticketService, reportService);
                    break;
                }
                else
                    break;
            }
        }

        finally
        {
            Console.CursorVisible = true;
            Console.Write("\u001b]111\u0007\u001b]110\u0007");
            Console.ResetColor();
            Console.Clear();
        }
    }

    // ==================== YUXARI MENYU PANELİ (1, 2, 3, 4) ====================
    private static Panel BuildTopBarPanel(string activeTab, int movieCount, int sessionCount)
    {
        string Tab(string key, string name, string id) =>
            activeTab == id
                ? $"[black on gold1 bold] {key} {name} [/]"
                : $"[cornsilk1 on #5A0F1D] {key} {name} [/]";

        var grid = new Grid().Expand();
        grid.AddColumn();
        grid.AddColumn(new GridColumn().RightAligned());

        string menu =
            $"[gold1 bold]🎬 CINEMAAPP ULTRA[/]  " +
                       $"{Tab("[[F]]", "Filmlər", "MOVIES")} " +
            $"{Tab("[[S]]", "Seanslar", "SESSIONS")} " +
            $"{Tab("[[K]]", "Bilet Kassası", "KASSA")} " +
            $"{Tab("[[H]]", "Hesabatlar", "REPORTS")} " +
             $"[white on darkred] [[ESC]] Çıxış [/]";

        string info =
            $"[gold1]●[/] [cornsilk1]Kassir: Murad[/]  [grey70]|[/]  " +
            $"[gold1]{DateTime.Now:dd.MM.yyyy HH:mm:ss}[/]  [grey70]|[/]  " +
            $"[cornsilk1]Baza: {CurrentStorage}[/]";

        grid.AddRow(menu, info);

        return new Panel(grid)
            .Border(BoxBorder.Rounded)
            .BorderColor(BorderGold)
            .Expand();
    }

    // ==================== 3 PANELLİ İNTERAKTİV KASSA (3) ====================
    private static void RunInteractiveBoxOffice(
        MovieService movieService,
        SessionService sessionService,
        TicketService ticketService,
        ReportService reportService)
    {
        int sessionIndex = 0;
        int selectedRow = 1;
        int selectedSeat = 1;
        string customerName = "—";
        int customerAge = 20;

        while (true)
        {
            Console.Clear();
            var movies = movieService.GetAll();
            var sessions = sessionService.GetAllOrderedByTime();
            var revenues = reportService.GetRevenueByMovie();
            decimal totalRevenue = revenues.Sum(r => r.TotalRevenue);
            int totalTickets = revenues.Sum(r => r.TicketCount);

            if (sessions.Count == 0)
            {
                var emptyLayout = new Layout("Root")
                    .SplitRows(
                        new Layout("Top").Size(3),
                        new Layout("Body"),
                        new Layout("Bottom").Size(3));

                emptyLayout["Top"].Update(BuildTopBarPanel("KASSA", movies.Count, 0));
                emptyLayout["Body"].Update(
                    new Panel("[gold1]Heç bir seans tapılmadı. Əvvəlcə [[1]] ilə film, [[2]] ilə seans əlavə edin.[/]")
                        .Border(BoxBorder.Rounded).BorderColor(BorderGold).Expand());
                emptyLayout["Bottom"].Update(
                    new Panel($"[cornsilk1]Ümumi Satış: {totalTickets} bilet | Gəlir: {totalRevenue:0.00} AZN | [[1-4]] Naviqasiya • [[ESC]] Çıxış[/]")
                        .Border(BoxBorder.Rounded).BorderColor(BorderCrimson).Expand());

                AnsiConsole.Write(emptyLayout);
            }
            else
            {
                if (sessionIndex >= sessions.Count) sessionIndex = 0;
                var currentSession = sessions[sessionIndex];
                var tickets = ticketService.GetBySessionId(currentSession.Id);

                var layout = new Layout("Root")
                    .SplitRows(
                        new Layout("Top").Size(3),
                        new Layout("Main").SplitColumns(
                            new Layout("Sessions").Ratio(2),
                            new Layout("SeatMap").Ratio(3),
                            new Layout("Checkout").Ratio(2)),
                        new Layout("Bottom").Size(3));

                layout["Top"].Update(BuildTopBarPanel("KASSA", movies.Count, sessions.Count));

                // 1. Sol Panel: Seanslar & Filmlər
                var sbSessions = new StringBuilder();
                for (int i = 0; i < sessions.Count; i++)
                {
                    var s = sessions[i];
                    if (i == sessionIndex)
                    {
                        sbSessions.AppendLine($"[black on gold1 bold] > {s.Id}. {Markup.Escape(s.MovieTitle)} [/]");
                        sbSessions.AppendLine($"[gold1]   Zal {s.Hall} • {s.StartTime:HH:mm} • {s.Price:0.00} AZN ★ SEÇİLİ[/]\n");
                    }
                    else
                    {
                        sbSessions.AppendLine($"[cornsilk1]   {s.Id}. {Markup.Escape(s.MovieTitle)}[/]");
                        sbSessions.AppendLine($"[grey78]   Zal {s.Hall} • {s.StartTime:HH:mm} • {s.Price:0.00} AZN[/]\n");
                    }
                }

                layout["Sessions"].Update(
                    new Panel(new Markup(sbSessions.ToString()))
                        .Header("[gold1 bold] 🎞️ SEANSLAR & FİLMLƏR [/]")
                        .Border(BoxBorder.Double)
                        .BorderColor(BorderGold)
                        .Expand());

                // 2. Orta Panel: Böyük, Geniş və Mərkəzləşdirilmiş 5x8 İnteraktiv Oturacaq Xəritəsi
                var mapSb = new StringBuilder();
                int screenWidth = 56;
                string screenTitle = "SCREEN / EKRAN";
                int padLeft = (screenWidth - screenTitle.Length) / 2;
                int padRight = screenWidth - screenTitle.Length - padLeft;

                mapSb.AppendLine($"[black on gold1 bold]{new string(' ', padLeft)}{screenTitle}{new string(' ', padRight)}[/]");
                mapSb.AppendLine($"[gold1]{new string('═', screenWidth)}[/]");
                mapSb.AppendLine();
                mapSb.AppendLine();

                for (int r = 1; r <= 5; r++)
                {
                    mapSb.Append($"[gold1 bold]Sıra {r}[/]   ");
                    for (int c = 1; c <= 8; c++)
                    {
                        bool isSold = tickets.Any(t => t.Row == r && t.Seat == c);
                        bool isSelected = (r == selectedRow && c == selectedSeat);

                        if (isSelected)
                            mapSb.Append($"[black on gold1 bold] >{c:00}< [/] ");
                        else if (isSold)
                            mapSb.Append("[white on #7A1424]  XX  [/] ");
                        else
                            mapSb.Append($"[white on #1B5E3A]  {c:00}  [/] ");
                    }
                    mapSb.AppendLine();
                    mapSb.AppendLine(); // Sıralar arasında geniş boşluq (aşağıya doğru uzadır)
                }

                int soldCount = tickets.Count;
                int freeCount = 40 - soldCount;
                double occupancy = soldCount * 100.0 / 40.0;
                int barLen = 30;
                int barFilled = (int)Math.Round(occupancy / 100.0 * barLen);
                string progressBar = new string('█', barFilled) + new string('░', barLen - barFilled);

                mapSb.AppendLine();
                mapSb.AppendLine($"[springgreen3]■[/] {freeCount} Boş    [red]■[/] {soldCount} Satılıb    [gold1]■[/] Seçilib: Sıra {selectedRow}, Yer {selectedSeat}");
                mapSb.AppendLine();
                mapSb.AppendLine($"[cornsilk1]Doluluq:[/] [gold1]{occupancy:0.0}%[/]  [gold1]{progressBar}[/]");
                mapSb.AppendLine();
                mapSb.AppendLine("[black on gold1]   ◄ GERİ   [/]        [black on springgreen1]   İRƏLİ ►   [/]");

                layout["SeatMap"].Update(
                    new Panel(Align.Center(new Markup(mapSb.ToString()), VerticalAlignment.Middle))
                        .Header($"[gold1 bold] 🎬 ZAL {currentSession.Hall} - İNTERAKTİV OTURACAQ XƏRİTƏSİ [/]")
                        .Border(BoxBorder.Double)
                        .BorderColor(BorderGold)
                        .Expand());


                // 3. Sağ Panel: Bilet Satış Paneli
                bool currentTaken = tickets.Any(t => t.Row == selectedRow && t.Seat == selectedSeat);
                string seatStatus = currentTaken ? "[red bold]SATILIB[/]" : "[springgreen1 bold]BOŞDUR[/]";

                var checkoutSb = new StringBuilder();
                checkoutSb.AppendLine($"[cornsilk1]• Film:[/]       [white bold]{Markup.Escape(currentSession.MovieTitle)}[/]");
                checkoutSb.AppendLine($"[cornsilk1]• Zal:[/]        [gold1]Zal {currentSession.Hall}[/]");
                checkoutSb.AppendLine($"[cornsilk1]• Seans:[/]      [gold1]{currentSession.StartTime:dd.MM.yyyy HH:mm}[/]");
                checkoutSb.AppendLine($"[cornsilk1]• Oturacaq:[/]   [gold1]Sıra {selectedRow}, Yer {selectedSeat}[/]");
                checkoutSb.AppendLine($"[cornsilk1]• Vəziyyət:[/]   {seatStatus}");
                checkoutSb.AppendLine($"[cornsilk1]• Qiymət:[/]     [gold1 bold]{currentSession.Price:0.00} AZN[/]");
                checkoutSb.AppendLine($"[cornsilk1]• YEKUN:[/]      [springgreen1 bold]{currentSession.Price:0.00} AZN[/]");
                checkoutSb.AppendLine();
                checkoutSb.AppendLine($"[cornsilk1]Müştəri:[/] [white]{Markup.Escape(customerName)}[/]  [grey78]({customerAge} yaş)[/]");
                checkoutSb.AppendLine();
                checkoutSb.AppendLine("[black on gold1 bold]   [[ENTER]] BİLETİ SAT (Kassa Çapı)   [/]");
                checkoutSb.AppendLine();
                checkoutSb.AppendLine("[white on darkred]      [[R]] BİLETİ QAYTAR / SİL        [/]");
                checkoutSb.AppendLine();
                checkoutSb.AppendLine($"[gold1]●[/] [cornsilk1]{Markup.Escape(_lastStatusMessage)}[/]");

                layout["Checkout"].Update(
                    new Panel(new Markup(checkoutSb.ToString()))
                        .Header("[gold1 bold] 🎟️ BİLET SATIŞ PANELİ [/]")
                        .Border(BoxBorder.Double)
                        .BorderColor(BorderGold)
                        .Expand());

                layout["Bottom"].Update(
                    new Panel(
                        $"[gold1]●[/] [cornsilk1]Rejim:[/] [gold1]CANLI (Red Velvet)[/]  [grey70]|[/]  " +
                        $"[cornsilk1]Ümumi Satış:[/] [springgreen1]{totalTickets} bilet[/]  [grey70]|[/]  " +
                        $"[cornsilk1]Günlük Gəlir:[/] [gold1]{totalRevenue:0.00} AZN[/]  [grey70]|[/]  " +
                        $"[grey78][[↑/↓/←/→]] Yer • [[Tab]] Seans • [[Enter]] Sat • [[F/S/K/H]] Menyu • [[ESC]] Çıxış[/]")
                        .Border(BoxBorder.Rounded)
                        .BorderColor(BorderCrimson)
                        .Expand());

                AnsiConsole.Write(layout);
            }

            ConsoleKey key = ConsoleKey.None;
            int w = Console.WindowWidth;
            int h = Console.WindowHeight;
            bool needRedraw = false;

            while (true)
            {
                if (Console.WindowWidth != w || Console.WindowHeight != h)
                {
                    needRedraw = true;
                    break;
                }

                var (pressedKey, clickX, clickY) = ConsoleMouse.TryReadInput();

                if (pressedKey.HasValue)
                {
                    key = pressedKey.Value;
                    break;
                }

                if (clickX.HasValue && clickY.HasValue)
                {
                    int x = clickX.Value;
                    int y = clickY.Value;

                    int sessionsRightX = (w * 2) / 7;
                    int seatMapRightX = (w * 5) / 7;

                    // 1) Yuxarı menyu sətri (Y == 1)
                    if (y == 1)
                    {
                        if (x >= 20 && x <= 32) { key = ConsoleKey.F; break; }
                        if (x >= 34 && x <= 46) { key = ConsoleKey.S; break; }
                        if (x >= 68 && x <= 82) { key = ConsoleKey.H; break; }
                        if (x >= 84 && x <= 98) { key = ConsoleKey.Escape; break; }
                    }
                    // 2) Sol panel: Seanslar & Filmlər ("4. Meşə dostları" və s.)
                    else if (x > 0 && x < sessionsRightX && y >= 4)
                    {
                        int clickedIndex = (y - 4) / 3;
                        if (clickedIndex >= 0 && clickedIndex < sessions.Count)
                        {
                            sessionIndex = clickedIndex;
                            selectedRow = 1;
                            selectedSeat = 1;
                            needRedraw = true;
                            break;
                        }
                    }


                    // 3) Orta panel: [◄ GERİ] və [İRƏLİ ►] düymələri
                    else if (x >= sessionsRightX && x < seatMapRightX)
                    {
                        int midX = (sessionsRightX + seatMapRightX) / 2;

                        // Sol yarıya klik -> GERİ
                        if (x < midX)
                        {
                            if (selectedSeat > 1)
                            {
                                selectedSeat--;
                            }
                            else if (selectedRow > 1)
                            {
                                selectedRow--;
                                selectedSeat = 8;
                            }
                        }
                        // Sağ yarıya klik -> İRƏLİ
                        else
                        {
                            if (selectedSeat < 8)
                            {
                                selectedSeat++;
                            }
                            else if (selectedRow < 5)
                            {
                                selectedRow++;
                                selectedSeat = 1;
                            }
                        }

                        needRedraw = true;
                        break;
                    }



                    // 4) Sağ panel: [ENTER] BİLETİ SAT və [R] BİLETİ QAYTAR düymələri
                    else if (x >= seatMapRightX && x < w)
                    {
                        if (y >= 13 && y <= 14) { key = ConsoleKey.Enter; break; }
                        if (y >= 15 && y <= 16) { key = ConsoleKey.R; break; }
                    }
                }

                System.Threading.Thread.Sleep(40);
            }

            if (needRedraw) continue;


            try
            {
                switch (key)
                {
                    case ConsoleKey.UpArrow: if (selectedRow > 1) selectedRow--; break;
                    case ConsoleKey.DownArrow: if (selectedRow < 5) selectedRow++; break;
                    case ConsoleKey.LeftArrow: if (selectedSeat > 1) selectedSeat--; break;
                    case ConsoleKey.RightArrow: if (selectedSeat < 8) selectedSeat++; break;
                    case ConsoleKey.Tab:
                        if (sessions.Count > 0)
                            sessionIndex = (sessionIndex + 1) % sessions.Count;
                        break;
                    case ConsoleKey.Enter:
                        if (sessions.Count == 0) break;
                        var current = sessions[sessionIndex];
                        var soldTickets = ticketService.GetBySessionId(current.Id);
                        if (soldTickets.Any(t => t.Row == selectedRow && t.Seat == selectedSeat))
                        {
                            _lastStatusMessage = "Bu oturacaq artıq satılıb!";
                            break;
                        }

                        Console.CursorVisible = true;
                        Console.Clear();
                        AnsiConsole.Write(BuildTopBarPanel("KASSA", movies.Count, sessions.Count));
                        AnsiConsole.MarkupLine($"\n[gold1 bold]🎫 Bilet satışı:[/] {Markup.Escape(current.MovieTitle)} (Zal {current.Hall}, Sıra {selectedRow}, Yer {selectedSeat}) [grey70](ləğv üçün ESC)[/]\n");

                        // 1) Müştərinin adı (ESC dəstəkli)
                        AnsiConsole.Markup("[gold1]Müştərinin adı:[/] ");
                        string nameInput = "";
                        bool saleCancelled = false;
                        while (true)
                        {
                            var k = Console.ReadKey(true);
                            if (k.Key == ConsoleKey.Escape) { saleCancelled = true; break; }
                            if (k.Key == ConsoleKey.Enter) { if (!string.IsNullOrWhiteSpace(nameInput)) break; else continue; }
                            if (k.Key == ConsoleKey.Backspace && nameInput.Length > 0) { nameInput = nameInput[..^1]; Console.Write("\b \b"); }
                            else if (!char.IsControl(k.KeyChar)) { nameInput += k.KeyChar; Console.Write(k.KeyChar); }
                        }

                        if (saleCancelled)
                        {
                            Console.CursorVisible = false;
                            _lastStatusMessage = "Bilet satışı ləğv edildi.";
                            break;
                        }

                        // 2) Müştərinin yaşı (ESC dəstəkli)
                        AnsiConsole.Markup("\n[gold1]Müştərinin yaşı:[/] ");
                        string ageInput = "";
                        while (true)
                        {
                            var k = Console.ReadKey(true);
                            if (k.Key == ConsoleKey.Escape) { saleCancelled = true; break; }
                            if (k.Key == ConsoleKey.Enter) { if (int.TryParse(ageInput, out _)) break; else continue; }
                            if (k.Key == ConsoleKey.Backspace && ageInput.Length > 0) { ageInput = ageInput[..^1]; Console.Write("\b \b"); }
                            else if (char.IsDigit(k.KeyChar)) { ageInput += k.KeyChar; Console.Write(k.KeyChar); }
                        }

                        Console.CursorVisible = false;
                        if (saleCancelled)
                        {
                            _lastStatusMessage = "Bilet satışı ləğv edildi.";
                            break;
                        }

                        customerName = nameInput.Trim();
                        customerAge = int.Parse(ageInput);

                        var ticket = ticketService.SellTicket(current.Id, selectedRow, selectedSeat, customerName, customerAge);
                        _lastStatusMessage = $"Bilet #{ticket.Id} satıldı!";
                        break;

                    case ConsoleKey.R:
                        if (sessions.Count == 0) break;
                        Console.CursorVisible = true;
                        Console.Clear();
                        AnsiConsole.Write(BuildTopBarPanel("KASSA", movies.Count, sessions.Count));
                        AnsiConsole.Markup("\n[gold1 bold]Qaytarılacaq bilet ID[/] [grey70](ləğv etmək üçün ESC basın)[/]: ");

                        string idInput = "";
                        bool cancelled = false;
                        while (true)
                        {
                            var k = Console.ReadKey(true);
                            if (k.Key == ConsoleKey.Escape)
                            {
                                cancelled = true;
                                break;
                            }
                            if (k.Key == ConsoleKey.Enter)
                            {
                                break;
                            }
                            if (k.Key == ConsoleKey.Backspace && idInput.Length > 0)
                            {
                                idInput = idInput[..^1];
                                Console.Write("\b \b");
                            }
                            else if (char.IsDigit(k.KeyChar))
                            {
                                idInput += k.KeyChar;
                                Console.Write(k.KeyChar);
                            }
                        }

                        Console.CursorVisible = false;
                        if (cancelled || string.IsNullOrWhiteSpace(idInput))
                        {
                            _lastStatusMessage = "Bilet qaytarma ləğv edildi.";
                            break;
                        }

                        if (int.TryParse(idInput, out int refundId))
                        {
                            ticketService.RefundTicket(refundId);
                            _lastStatusMessage = $"Bilet #{refundId} qaytarıldı.";
                        }
                        break;

                    case ConsoleKey.F:
                    case ConsoleKey.S:
                    case ConsoleKey.H:
                        string next = key.ToString();
                        Console.CursorVisible = true;
                        while (next is "F" or "S" or "H")
                        {
                            if (next == "F")
                                next = RunMoviesMenu(movieService, sessionService);
                            else if (next == "S")
                                next = RunSessionsMenu(sessionService, movieService);
                            else if (next == "H")
                            {
                                RunReportsMenu(reportService, movieService, sessionService);
                                next = "K";
                            }
                        }
                        Console.CursorVisible = false;
                        break;
                    case ConsoleKey.K:
                        // Artıq Kassadayıq
                        break;
                    case ConsoleKey.Escape:
                        return;
                }

                }
            catch (Exception ex)
            {
                _lastStatusMessage = $"Xəta: {ex.Message}";
                Console.CursorVisible = false;
            }
        }
    }

    // ==================== FİLMLƏR (1) - Donmayan versiya ====================
    // ==================== FİLMLƏR (F) - Tam Ekran Layout ====================
    // ==================== FİLMLƏR (F) - Böyük CinemaApp Loqolu Layout ====================
    private static string RunMoviesMenu(MovieService movieService, SessionService sessionService)
    {
        // Neon animasiya rəngləri (işıq dalğası effekti üçün)
        string[] neonColors = { "aqua", "deepskyblue1", "magenta1", "hotpink", "yellow1", "springgreen1" };
        string[] logoLines =
        {
                " ██████╗██╗███╗   ██╗███████╗███╗   ███╗ █████╗   █████╗ ██████╗ ██████╗ ",
                "██╔════╝██║████╗  ██║██╔════╝████╗ ████║██╔══██╗ ██╔══██╗██╔══██╗██╔══██╗",
                "██║     ██║██╔██╗ ██║█████╗  ██╔████╔██║███████║ ███████║██████╔╝██████╔╝",
                "██║     ██║██║╚██╗██║██╔══╝  ██║╚██╔╝██║██╔══██║ ██╔══██║██╔═══╝ ██╔═══╝ ",
                "╚██████╗██║██║ ╚████║███████╗██║ ╚═╝ ██║██║  ██║ ██║  ██║██║     ██║     ",
                " ╚═════╝╚═╝╚═╝  ╚═══╝╚══════╝╚═╝     ╚═╝╚═╝  ╚═╝ ╚═╝  ╚═╝╚═╝     ╚═╝     "
            };

        while (true)
        {
            Console.Clear();
            var movies = movieService.GetAll();
            var table = new Table().Expand().Border(TableBorder.Rounded).BorderColor(Color.Aqua);
            table.AddColumn("[aqua bold]ID[/]");
            table.AddColumn("[aqua bold]Film adı[/]");
            table.AddColumn("[aqua bold]Janr[/]");
            table.AddColumn("[aqua bold]Müddət[/]");
            table.AddColumn("[aqua bold]Yaş həddi[/]");

            foreach (var m in movies)
                table.AddRow(m.Id.ToString(), Markup.Escape(m.Title), Markup.Escape(m.Genre), $"{m.DurationMinutes} dəq", $"{m.AgeLimit}+");

            // Cədvəlin özündən aşağıda boşluq qalmaması üçün dəqiq hündürlük
            int tableSize = Math.Min(12, movies.Count + 6);

            var layout = new Layout("Root")
                .SplitRows(
                    new Layout("Top").Size(3),
                    new Layout("Table").Size(tableSize),
                    new Layout("Banner"),
                    new Layout("Bottom").Size(3));

            ConsoleKey key = ConsoleKey.None;
            int frame = 0;

            // Canlı neon işıq animasiyası + KLAVİATURA VƏ SİÇAN dəstəyi
            AnsiConsole.Live(layout)
                .AutoClear(false)
                .Start(ctx =>
                {
                    while (true)
                    {
                        var (pressedKey, clickX, clickY) = ConsoleMouse.TryReadInput();

                        if (pressedKey.HasValue)
                        {
                            key = pressedKey.Value;
                            break;
                        }

                        // Yuxarı menyu sətrinə (Y = 1) kliklənəndə uyğun taba keç
                        if (clickY == 1 && clickX.HasValue)
                        {
                            int x = clickX.Value;
                            if (x >= 20 && x <= 32) { key = ConsoleKey.F; break; }
                            if (x >= 34 && x <= 46) { key = ConsoleKey.S; break; }
                            if (x >= 48 && x <= 66) { key = ConsoleKey.K; break; }
                            if (x >= 68 && x <= 82) { key = ConsoleKey.H; break; }
                            if (x >= 84 && x <= 98) { key = ConsoleKey.Escape; break; }
                        }

                        string borderCol = neonColors[frame % neonColors.Length];
                        string subGlow = neonColors[(frame + 3) % neonColors.Length];
                        string star = (frame % 2 == 0) ? "✦" : "★";

                        var coloredLogo = new System.Text.StringBuilder();
                        for (int i = 0; i < logoLines.Length; i++)
                        {
                            string c = neonColors[(frame + i) % neonColors.Length];
                            coloredLogo.Append($"[{c} bold]{logoLines[i]}[/]\n");
                        }

                        var bannerContent = new Rows(
                            new Rule($"[{subGlow}]{star}  N E O N   C I N E M A   M O D E  {star}[/]").RuleStyle(Style.Parse(borderCol)),
                            new Text(""),
                            new Markup(coloredLogo.ToString().TrimEnd('\n')).Centered(),
                            new Text(""),
                            new Markup($"[{subGlow} bold]{star}   [/][aqua bold]R E D   V E L V E T[/][magenta1 bold]   •   U L T R A   C I N E M A   S Y S T E M[/][{subGlow} bold]   {star}[/]").Centered(),
                            new Text(""),
                            new Rule($"[{borderCol}]{star}[/]").RuleStyle(Style.Parse(subGlow)));

                        layout["Top"].Update(BuildTopBarPanel("MOVIES", movies.Count, sessionService.GetAllOrderedByTime().Count));
                        layout["Table"].Update(new Panel(table)
                            .Header("[aqua bold] 🎥 FİLMLƏR [/]")
                            .BorderColor(Color.DeepSkyBlue1)
                            .Expand());
                        layout["Banner"].Update(new Panel(Align.Center(bannerContent, VerticalAlignment.Middle))
                            .Border(BoxBorder.Double)
                            .BorderColor(Color.FromInt32(frame % 2 == 0 ? 51 : 201))
                            .Expand());
                        layout["Bottom"].Update(new Panel(
                            "[aqua bold][[1]][/] Yeni film əlavə et   [magenta1 bold][[2]][/] Filmi sil   [grey70]|[/]   [cornsilk1][[S]] Seanslar  [[K]] Kassa  [[H]] Hesabatlar  [[ESC]] Çıxış[/]")
                            .Border(BoxBorder.Rounded)
                            .BorderColor(Color.Magenta1)
                            .Expand());

                        ctx.Refresh();
                        System.Threading.Thread.Sleep(140);
                        frame++;
                    }
                });



            if (key == ConsoleKey.Escape || key == ConsoleKey.K) return "K";
            if (key == ConsoleKey.S) return "S";
            if (key == ConsoleKey.H) return "H";

            if (key == ConsoleKey.D1 || key == ConsoleKey.NumPad1)
            {
                Console.Clear();
                AnsiConsole.Write(BuildTopBarPanel("MOVIES", movies.Count, sessionService.GetAllOrderedByTime().Count));
                string title = ReadText("\nFilm adı");
                string genre = ReadText("Janr");
                int duration = ReadInt("Müddət (dəqiqə)");
                int ageLimit = ReadInt("Yaş həddi (0, 6, 12, 16, 18)");
                movieService.Add(title, genre, duration, ageLimit);
                ShowMessage("Film uğurla əlavə edildi!", false);
            }
            else if (key == ConsoleKey.D2 || key == ConsoleKey.NumPad2)
            {
                Console.Clear();
                AnsiConsole.Write(BuildTopBarPanel("MOVIES", movies.Count, sessionService.GetAllOrderedByTime().Count));
                int id = ReadInt("\nSilinəcək film ID");
                movieService.Delete(id);
                ShowMessage("Film silindi.", false);
            }
        }
    }


    // ==================== SEANSLAR (S) - Pro Dashboard Layout ====================
    private static string RunSessionsMenu(SessionService sessionService, MovieService movieService)
    {
        while (true)
        {
            Console.Clear();
            var sessions = sessionService.GetAllOrderedByTime();
            var movies = movieService.GetAll();

            // 1) Əsas Cədvəl
            var table = new Table().Expand().Border(TableBorder.Rounded).BorderColor(BorderGold);
            table.AddColumn("[gold1]ID[/]");
            table.AddColumn("[gold1]Film[/]");
            table.AddColumn("[gold1]Zal[/]");
            table.AddColumn("[gold1]Başlama[/]");
            table.AddColumn("[gold1]Bitmə[/]");
            table.AddColumn(new TableColumn("[gold1]Qiymət[/]").RightAligned());

            foreach (var s in sessions)
                table.AddRow(
                    s.Id.ToString(),
                    Markup.Escape(s.MovieTitle),
                    $"[deepskyblue1]Zal {s.Hall}[/]",
                    s.StartTime.ToString("dd.MM.yyyy HH:mm"),
                    s.EndTime.ToString("HH:mm"),
                    $"[gold1 bold]{s.Price:0.00} AZN[/]");

            // 2) Statistik Xülasə Kartları (Boşluğu dolduran hissə)
            decimal avgPrice = sessions.Count > 0 ? sessions.Average(s => s.Price) : 0;
            decimal maxPrice = sessions.Count > 0 ? sessions.Max(s => s.Price) : 0;
            var nextSession = sessions.OrderBy(s => s.StartTime).FirstOrDefault();

            var statsGrid = new Grid().Expand();
            statsGrid.AddColumn(new GridColumn().Centered());
            statsGrid.AddColumn(new GridColumn().Centered());
            statsGrid.AddColumn(new GridColumn().Centered());
            statsGrid.AddColumn(new GridColumn().Centered());
            statsGrid.AddRow(
                $"[cornsilk1]Cəmi Seans[/]\n[springgreen1 bold]{sessions.Count} ədəd[/]",
                $"[cornsilk1]Orta Qiymət[/]\n[gold1 bold]{avgPrice:0.00} AZN[/]",
                $"[cornsilk1]Ən Yüksək Qiymət[/]\n[orange1 bold]{maxPrice:0.00} AZN[/]",
                $"[cornsilk1]Növbəti Seans[/]\n[deepskyblue1 bold]{(nextSession != null ? nextSession.StartTime.ToString("HH:mm") + " (Zal " + nextSession.Hall + ")" : "-")}[/]");

            // 3) Zallar üzrə seans sayı qrafiki (BarChart)
            int chartWidth = Math.Max(40, (Console.WindowWidth / 2) - 10);
            var hallChart = new BarChart()
                .Width(chartWidth)
                .Label("[gold1 bold]🎬 Zallar üzrə seans sayı[/]")
                .CenterLabel();

            var hallGroups = sessions.GroupBy(s => s.Hall).OrderBy(g => g.Key);
            Color[] colors = { Color.Gold1, Color.SpringGreen1, Color.DeepSkyBlue1, Color.Orange1 };
            int idx = 0;
            foreach (var g in hallGroups)
            {
                hallChart.AddItem($"Zal {g.Key}", g.Count(), colors[idx % colors.Length]);
                idx++;
            }

            // 4) Qısa İpucu / Qayda Paneli
            var tipsPanel = new Panel(new Rows(
                new Markup("[gold1 bold]• Yeni Seans:[/] [cornsilk1][[1]] düyməsini basaraq film ID, zal (1-3), tarix və qiymət daxil edin.[/]\n"),
                new Markup("[gold1 bold]• Tarix Formatı:[/] [grey78]dd.MM.yyyy HH:mm (məsələn: 20.12.2026 19:00)[/]\n"),
                new Markup("[gold1 bold]• Seansı Silmək:[/] [cornsilk1][[2]] düyməsini basıb cədvəldəki ID-ni yazın.[/]\n"),
                new Markup("[gold1 bold]• Sürətli Keçid:[/] [cornsilk1][[F]] Filmlər  |  [[K]] Bilet Kassası  |  [[H]] Hesabatlar[/]")))
                .Header("[gold1 bold] 💡 KÖMƏK VƏ QAYDALAR [/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(BorderGold)
                .Expand();

            // Layout: Yuxarı Bar -> Cədvəl -> Xülasə -> (Qrafik | Qaydalar) -> Alt Bar
            var layout = new Layout("Root")
                .SplitRows(
                    new Layout("Top").Size(3),
                    new Layout("Table").Ratio(2),
                    new Layout("Stats").Size(4),
                    new Layout("Widgets").Ratio(2).SplitColumns(
                        new Layout("Chart"),
                        new Layout("Tips")),
                    new Layout("Bottom").Size(3));

            layout["Top"].Update(BuildTopBarPanel("SESSIONS", movies.Count, sessions.Count));
            layout["Table"].Update(new Panel(table).Header("[gold1 bold] 🗓️ SEANSLAR CƏDVƏLİ [/]").BorderColor(BorderCrimson).Expand());
            layout["Stats"].Update(new Panel(statsGrid).Border(BoxBorder.Double).BorderColor(BorderGold).Expand());
            layout["Chart"].Update(new Panel(hallChart).Header("[gold1 bold] 📊 ZAL YÜKLÜLÜYÜ [/]").BorderColor(BorderCrimson).Expand());
            layout["Tips"].Update(tipsPanel);
            layout["Bottom"].Update(new Panel(
                "[gold1 bold][[1]][/] Yeni seans əlavə et   [gold1 bold][[2]][/] Seansı sil   [grey70]|[/]   [cornsilk1][[F]] Filmlər  [[K]] Kassa  [[H]] Hesabatlar  [[ESC]] Çıxış[/]")
                .Border(BoxBorder.Rounded).BorderColor(BorderGold).Expand());

            AnsiConsole.Write(layout);

            var keyOrNull = WaitKeyOrResize();
            if (keyOrNull == null) continue;
            var key = keyOrNull.Value;

            if (key == ConsoleKey.Escape || key == ConsoleKey.K) return "K";
            if (key == ConsoleKey.F) return "F";
            if (key == ConsoleKey.H) return "H";

            if (key == ConsoleKey.D1 || key == ConsoleKey.NumPad1)
            {
                Console.Clear();
                AnsiConsole.Write(BuildTopBarPanel("SESSIONS", movies.Count, sessions.Count));
                int movieId = ReadInt("\nFilm ID");
                int hall = ReadInt("Zal nömrəsi (1-3)");
                string timeText = ReadText("Başlama vaxtı (məs: 20.12.2026 19:00)");
                if (!DateTime.TryParseExact(timeText, "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var startTime))
                {
                    ShowMessage("Tarix formatı səhvdir (dd.MM.yyyy HH:mm).", true);
                    continue;
                }
                decimal price = ReadDecimal("Qiymət (AZN)");
                sessionService.Add(movieId, hall, startTime, price);
                ShowMessage("Seans əlavə edildi!", false);
            }
            else if (key == ConsoleKey.D2 || key == ConsoleKey.NumPad2)
            {
                Console.Clear();
                AnsiConsole.Write(BuildTopBarPanel("SESSIONS", movies.Count, sessions.Count));
                int id = ReadInt("\nSilinəcək seans ID");
                sessionService.Delete(id);
                ShowMessage("Seans silindi.", false);
            }
        }
    }


    // ==================== HESABATLAR (H) - Yenilənmiş Dizayn ====================
    private static string RunReportsMenu(ReportService reportService, MovieService movieService, SessionService sessionService)
    {
        Console.Clear();
        var revenues = reportService.GetRevenueByMovie();

        var table = new Table().Expand().Border(TableBorder.Rounded).BorderColor(BorderGold);
        table.AddColumn("[gold1]Film[/]");
        table.AddColumn(new TableColumn("[gold1]Satılan bilet[/]").Centered());
        table.AddColumn(new TableColumn("[gold1]Ümumi gəlir[/]").RightAligned());

        int chartWidth = Math.Max(60, Console.WindowWidth - 12);
        var chart = new BarChart()
            .Width(chartWidth)
            .Label("[gold1 bold]📊 Film üzrə gəlir müqayisəsi (AZN)[/]")
            .CenterLabel();

        Color[] barColors = { Color.Gold1, Color.SpringGreen1, Color.Orange1, Color.DeepSkyBlue1, Color.Violet };
        int colorIndex = 0;

        int totalTickets = 0;
        decimal totalRevenue = 0;
        string topMovie = "-";
        decimal topRev = -1;

        foreach (var r in revenues)
        {
            table.AddRow(
                Markup.Escape(r.MovieTitle),
                $"[springgreen1]{r.TicketCount}[/]",
                $"[gold1 bold]{r.TotalRevenue:0.00} AZN[/]");

            chart.AddItem(r.MovieTitle, (double)r.TotalRevenue, barColors[colorIndex % barColors.Length]);
            colorIndex++;

            totalTickets += r.TicketCount;
            totalRevenue += r.TotalRevenue;
            if (r.TotalRevenue > topRev)
            {
                topRev = r.TotalRevenue;
                topMovie = r.MovieTitle;
            }
        }

        // Sağ/alt üçün qısa xülasə kartı
        var summaryGrid = new Grid().Expand();
        summaryGrid.AddColumn(new GridColumn().Centered());
        summaryGrid.AddColumn(new GridColumn().Centered());
        summaryGrid.AddColumn(new GridColumn().Centered());
        summaryGrid.AddRow(
            $"[cornsilk1]Cəmi Satılan Bilet[/]\n[springgreen1 bold]{totalTickets} ədəd[/]",
            $"[cornsilk1]Ümumi Gəlir[/]\n[gold1 bold]{totalRevenue:0.00} AZN[/]",
            $"[cornsilk1]Ən Çox Gəlir Gətirən[/]\n[orange1 bold]{Markup.Escape(topMovie)}[/]");

        var chartContainer = new Rows(
            new Text(""),
            chart,
            new Text(""),
            new Rule("[grey70]XÜLASƏ[/]").RuleStyle(Style.Parse("grey50")),
            summaryGrid);

        var layout = new Layout("Root")
            .SplitRows(
                new Layout("Top").Size(3),
                new Layout("Table").Ratio(1),
                new Layout("Chart").Ratio(2),
                new Layout("Bottom").Size(3));

        layout["Top"].Update(BuildTopBarPanel("REPORTS", movieService.GetAll().Count, sessionService.GetAllOrderedByTime().Count));
        layout["Table"].Update(new Panel(table).Header("[gold1 bold] 📋 FİLM ÜZRƏ GƏLİR CƏDVƏLİ [/]").BorderColor(BorderCrimson).Expand());
        layout["Chart"].Update(new Panel(chartContainer).Header("[gold1 bold] 📈 GƏLİR PAYLANMASI VƏ XÜLASƏ [/]").Border(BoxBorder.Double).BorderColor(BorderGold).Expand());
        layout["Bottom"].Update(new Panel(
            "[cornsilk1][[F]] Filmlər   [[S]] Seanslar   [[K]] Bilet Kassası   [[ESC]] Çıxış[/]")
            .Border(BoxBorder.Rounded).BorderColor(BorderCrimson).Expand());

        AnsiConsole.Write(layout);
        while (true)
        {
            var keyOrNull = WaitKeyOrResize();
            if (keyOrNull == null) return "H";
            var key = keyOrNull.Value;

            if (key == ConsoleKey.F) return "F";
            if (key == ConsoleKey.S) return "S";
            if (key == ConsoleKey.K || key == ConsoleKey.Escape) return "K";
        }

    }
    private static ConsoleKey? WaitKeyOrResize()
    {
        int w = Console.WindowWidth;
        int h = Console.WindowHeight;

        while (true)
        {
            if (Console.WindowWidth != w || Console.WindowHeight != h)
                return null; // Pəncərənin ölçüsü dəyişdi -> dərhal yenidən çək

            var (pressedKey, clickX, clickY) = ConsoleMouse.TryReadInput();

            if (pressedKey.HasValue)
                return pressedKey.Value;

            // Yuxarı menyu sətrinə (Y = 1) kliklənəndə uyğun taba keç
            if (clickY == 1 && clickX.HasValue)
            {
                int x = clickX.Value;
                if (x >= 20 && x <= 32) return ConsoleKey.F;
                if (x >= 34 && x <= 46) return ConsoleKey.S;
                if (x >= 48 && x <= 66) return ConsoleKey.K;
                if (x >= 68 && x <= 82) return ConsoleKey.H;
                if (x >= 84 && x <= 98) return ConsoleKey.Escape;
            }

            System.Threading.Thread.Sleep(50);
        }
    }




    private static void ShowMessage(string message, bool isError)
    {
        var color = isError ? Color.Red : Color.SpringGreen1;
        AnsiConsole.Write(new Panel($"[{color}]{Markup.Escape(message)}[/]").Border(BoxBorder.Rounded).BorderColor(color));
        AnsiConsole.MarkupLine("[grey78]Davam etmək üçün Enter basın...[/]");
        Console.ReadLine();
    }

    private static string ReadText(string label) =>
        AnsiConsole.Ask<string>($"[gold1]{label}:[/] ");

    private static int ReadInt(string label) =>
        AnsiConsole.Ask<int>($"[gold1]{label}:[/] ");

    private static decimal ReadDecimal(string label) =>
        AnsiConsole.Ask<decimal>($"[gold1]{label}:[/] ");
}



internal static class ConsoleMouse
{
    private const int STD_INPUT_HANDLE = -10;
    private const uint ENABLE_MOUSE_INPUT = 0x0010;
    private const uint ENABLE_EXTENDED_FLAGS = 0x0080;
    private const uint ENABLE_QUICK_EDIT_MODE = 0x0040;
    private const uint ENABLE_WINDOW_INPUT = 0x0008;

    private const ushort KEY_EVENT = 0x0001;
    private const ushort MOUSE_EVENT = 0x0002;
    private const uint FROM_LEFT_1ST_BUTTON_PRESSED = 0x0001;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

    [DllImport("kernel32.dll", EntryPoint = "ReadConsoleInputW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool ReadConsoleInput(IntPtr hConsoleInput, [Out] INPUT_RECORD[] lpBuffer, uint nLength, out uint lpNumberOfEventsRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNumberOfConsoleInputEvents(IntPtr hConsoleInput, out uint lpcNumberOfEvents);

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUT_RECORD
    {
        [FieldOffset(0)] public ushort EventType;
        [FieldOffset(4)] public KEY_EVENT_RECORD KeyEvent;
        [FieldOffset(4)] public MOUSE_EVENT_RECORD MouseEvent;
    }

    [StructLayout(LayoutKind.Explicit, CharSet = CharSet.Unicode)]
    private struct KEY_EVENT_RECORD
    {
        [FieldOffset(0)] public int bKeyDown;
        [FieldOffset(10)] public char UnicodeChar;
        [FieldOffset(6)] public ushort wVirtualKeyCode;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct COORD { public short X; public short Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSE_EVENT_RECORD
    {
        public COORD dwMousePosition;
        public uint dwButtonState;
        public uint dwControlKeyState;
        public uint dwEventFlags;
    }

    public static void Enable()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return;
        IntPtr handle = GetStdHandle(STD_INPUT_HANDLE);
        if (GetConsoleMode(handle, out uint mode))
        {
            mode |= ENABLE_MOUSE_INPUT | ENABLE_EXTENDED_FLAGS | ENABLE_WINDOW_INPUT;
            mode &= ~ENABLE_QUICK_EDIT_MODE; // Kliklərin mətn seçimi kimi qəbul olunmaması üçün
            SetConsoleMode(handle, mode);
        }
    }

    public static (ConsoleKey? Key, int? ClickX, int? ClickY) TryReadInput()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            if (Console.KeyAvailable) return (Console.ReadKey(true).Key, null, null);
            return (null, null, null);
        }

        IntPtr handle = GetStdHandle(STD_INPUT_HANDLE);
        if (!GetNumberOfConsoleInputEvents(handle, out uint count) || count == 0)
            return (null, null, null);

        var buffer = new INPUT_RECORD[1];
        if (!ReadConsoleInput(handle, buffer, 1, out uint read) || read == 0)
            return (null, null, null);

        var rec = buffer[0];
        if (rec.EventType == KEY_EVENT && rec.KeyEvent.bKeyDown != 0)
            return ((ConsoleKey)rec.KeyEvent.wVirtualKeyCode, null, null);

        if (rec.EventType == MOUSE_EVENT && rec.MouseEvent.dwEventFlags == 0 &&
            (rec.MouseEvent.dwButtonState & FROM_LEFT_1ST_BUTTON_PRESSED) != 0)
        {
            return (null, rec.MouseEvent.dwMousePosition.X, rec.MouseEvent.dwMousePosition.Y);
        }

        return (null, null, null);
    }
}


