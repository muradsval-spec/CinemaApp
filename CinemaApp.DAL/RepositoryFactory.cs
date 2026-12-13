using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.DAL
{
    public static class RepositoryFactory
    {
        public static string GetDataDirectory()
        {
            string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string appFolder = Path.Combine(documentsPath, "CinemaApp");
            Directory.CreateDirectory(appFolder);
            return appFolder;
        }

        public static IMovieRepository CreateMovieRepository(StorageType storageType) =>
            storageType == StorageType.File
                ? new FileMovieRepository(Path.Combine(GetDataDirectory(), "movies.txt"))
                : new InMemoryMovieRepository();

        public static ISessionRepository CreateSessionRepository(StorageType storageType) =>
            storageType == StorageType.File
                ? new FileSessionRepository(Path.Combine(GetDataDirectory(), "sessions.txt"))
                : new InMemorySessionRepository();

        public static ITicketRepository CreateTicketRepository(StorageType storageType) =>
            storageType == StorageType.File
                ? new FileTicketRepository(Path.Combine(GetDataDirectory(), "tickets.txt"))
                : new InMemoryTicketRepository();
    }
}
