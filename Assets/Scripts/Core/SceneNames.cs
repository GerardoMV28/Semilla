namespace MisionBotanica.Core
{
    public static class SceneNames
    {
        public const string Splash = "00_Splash";
        public const string MainMenu = "01_MainMenu";
        public const string Level1 = "02_Nivel1_Exploracion";
        public const string Level2 = "03_Nivel2_ZonaDeFuego";
        public const string Level3 = "04_Nivel3_Puzzle";

        public static string GetLevelScene(int levelIndex)
        {
            switch (levelIndex)
            {
                case 1: return Level1;
                case 2: return Level2;
                case 3: return Level3;
                default: return MainMenu;
            }
        }
    }

    public enum GameState
    {
        Playing,
        Paused,
        LevelComplete,
        GameOver
    }
}
