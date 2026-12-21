namespace backgroundClient.Classes
{
    // Identité de l'application : un seul endroit pour changer le nom
    public static class AppInfo
    {
        // Nom affiché et nom du dossier de données (%AppData%\GlassBar-TbG)
        public const string Name = "GlassBar-TbG";

        // Identifiant Windows (AppUserModelID) : sert à associer chaque groupe à son icône dans la barre des tâches
        public const string AppId = "GlassBarTbG";

        // Nom du programme qui affiche les fenêtres des groupes (sans .exe)
        public const string BackgroundName = "GlassBar-TbG Background";
    }
}
