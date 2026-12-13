using CinemaApp.DAL;


namespace CinemaApp.BLL
{
    public class MovieService
    {
        private static readonly int[] AllowedAgeLimits = [0, 6, 12, 16, 18];
        private readonly IMovieRepository _movieRepository;
        private readonly ISessionRepository _sessionRepository;

        public MovieService() : this(new InMemoryMovieRepository(), new InMemorySessionRepository())
        {
        }

        public MovieService(IMovieRepository movieRepository)
            : this(movieRepository, new InMemorySessionRepository())
        {
        }

        public MovieService(IMovieRepository movieRepository, ISessionRepository sessionRepository)
        {
            _movieRepository = movieRepository;
            _sessionRepository = sessionRepository;
        }
        public MovieService(StorageType storageType)
        : this(
            RepositoryFactory.CreateMovieRepository(storageType),
            RepositoryFactory.CreateSessionRepository(storageType))
        {
        }

        public List<MovieDto> GetAll()
        {
            return _movieRepository.GetAll()
                .OrderBy(m => m.Id)
                .Select(MapToDto)
                .ToList();
        }

        public MovieDto? GetById(int id)
        {
            var movie = _movieRepository.GetById(id);
            return movie is null ? null : MapToDto(movie);
        }

        public List<MovieDto> SearchByTitle(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return GetAll();

            string cleanQuery = query.Trim();
            return _movieRepository.GetAll()
                .Where(m => m.Title.Contains(cleanQuery, StringComparison.OrdinalIgnoreCase))
                .OrderBy(m => m.Id)
                .Select(MapToDto)
                .ToList();
        }

        public MovieDto Add(string title, string genre, int durationMinutes, int ageLimit)
        {
            string cleanTitle = ValidateAndNormalizeTitle(title, excludeMovieId: null);
            string cleanGenre = string.IsNullOrWhiteSpace(genre) ? "Digər" : genre.Trim();
            ValidateDuration(durationMinutes);
            ValidateAgeLimit(ageLimit);

            var movie = new Movie
            {
                Title = cleanTitle,
                Genre = cleanGenre,
                DurationMinutes = durationMinutes,
                AgeLimit = ageLimit
            };

            _movieRepository.Add(movie);
            return MapToDto(movie);
        }

        public void Update(int id, string title, string genre, int durationMinutes, int ageLimit)
        {
            var existing = _movieRepository.GetById(id);
            if (existing is null)
                throw new ArgumentException($"{id} nömrəli film tapılmadı.");

            string cleanTitle = ValidateAndNormalizeTitle(title, excludeMovieId: id);
            string cleanGenre = string.IsNullOrWhiteSpace(genre) ? "Digər" : genre.Trim();
            ValidateDuration(durationMinutes);
            ValidateAgeLimit(ageLimit);

            existing.Title = cleanTitle;
            existing.Genre = cleanGenre;
            existing.DurationMinutes = durationMinutes;
            existing.AgeLimit = ageLimit;

            _movieRepository.Update(existing);
        }

        public void Delete(int id)
        {
            var existing = _movieRepository.GetById(id);
            if (existing is null)
                throw new ArgumentException($"{id} nömrəli film tapılmadı.");

            int sessionCount = _sessionRepository.GetAll().Count(s => s.MovieId == id);
            if (sessionCount > 0)
                throw new ArgumentException($"Bu filmin {sessionCount} seansı var, əvvəlcə onları silin.");

            _movieRepository.Delete(id);
        }

        private string ValidateAndNormalizeTitle(string title, int? excludeMovieId)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Filmin adı boş ola bilməz.");

            string cleanTitle = title.Trim();
            bool duplicate = _movieRepository.GetAll()
                .Any(m => m.Id != excludeMovieId &&
                          string.Equals(m.Title, cleanTitle, StringComparison.OrdinalIgnoreCase));

            if (duplicate)
                throw new ArgumentException($"'{cleanTitle}' adlı film artıq var.");

            return cleanTitle;
        }

        private static void ValidateDuration(int durationMinutes)
        {
            if (durationMinutes < 30 || durationMinutes > 300)
                throw new ArgumentException("Müddət 30 ilə 300 dəqiqə arasında olmalıdır.");
        }

        private static void ValidateAgeLimit(int ageLimit)
        {
            if (!AllowedAgeLimits.Contains(ageLimit))
                throw new ArgumentException("Yaş həddi yalnız 0, 6, 12, 16 və ya 18 olmalıdır.");
        }

        private static MovieDto MapToDto(Movie movie)
        {
            return new MovieDto
            {
                Id = movie.Id,
                Title = movie.Title,
                Genre = movie.Genre,
                DurationMinutes = movie.DurationMinutes,
                AgeLimit = movie.AgeLimit
            };
        }
    }
}


        
