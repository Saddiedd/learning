using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;



// Здесь создаётся подключение к SQLite и создание базы данных с указанными флагами. Короче конфигурация

namespace DBapp
{
    public static class Constants
    {
        public const string DatabaseFilename = "DBapp.db3";

        public const SQLite.SQLiteOpenFlags Flags =
            SQLite.SQLiteOpenFlags.Create | SQLite.SQLiteOpenFlags.ReadWrite | SQLite.SQLiteOpenFlags.SharedCache;
    
        public static string DatabasePath => Path.Combine(FileSystem.AppDataDirectory, DatabaseFilename);
        //C:\Users\<имя_пользователя>\AppData\Local\Packages\<имя_приложения>\LocalState\DBapp.db3
    }
}
