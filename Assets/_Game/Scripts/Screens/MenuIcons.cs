using System.Collections.Generic;
using UnityEngine;

namespace FutebolDeBotao
{
    /// <summary>
    /// Ícones dos botões pequenos do Menu (Loja, Rádio, Ranking, Conquistas e Configurações). Com um sprite (arquivo ou recorte de folha) em
    /// Resources/IconesMenu com o nome do ícone (Loja, Radio, Ranking, Conquistas, Configuracoes), usa ele; senão, um desenho
    /// PROVISÓRIO de 16x16 feito aqui, só para marcar o lugar até a arte do usuário chegar.
    /// </summary>
    public static class MenuIcons
    {
        public const string Folder = "IconesMenu";
        public const string Shop = "Loja";
        public const string Settings = "Configuracoes";
        public const string Ranking = "Ranking";
        public const string Achievements = "Conquistas";
        public const string Radio = "Radio";

        private static readonly Dictionary<string, Sprite> cache = new();

        // W = branco, Y = amarelo, . = vazio. Linha de cima primeiro.
        private static readonly Dictionary<string, string[]> Drawings = new()
        {
            [Shop] = new[]
            {
                "................",
                "......WWWW......",
                ".....W....W.....",
                ".....W....W.....",
                ".....W....W.....",
                "..WWWWWWWWWWWW..",
                "..WWWWWWWWWWWW..",
                "..WWWWWWWWWWWW..",
                "..WWWWWWWWWWWW..",
                "..WWWWWWWWWWWW..",
                "..WWWWWWWWWWWW..",
                "..WWWWWWWWWWWW..",
                "..WWWWWWWWWWWW..",
                "..WWWWWWWWWWWW..",
                "................",
                "................",
            },
            [Settings] = new[]
            {
                "................",
                ".......WW.......",
                "...WW..WW..WW...",
                "...WWWWWWWWWW...",
                "....WWWWWWWW....",
                "....WWW..WWW....",
                ".WWWWW....WWWWW.",
                ".WWWW......WWWW.",
                ".WWWW......WWWW.",
                ".WWWWW....WWWWW.",
                "....WWW..WWW....",
                "....WWWWWWWW....",
                "...WWWWWWWWWW...",
                "...WW..WW..WW...",
                ".......WW.......",
                "................",
            },
            [Ranking] = new[]
            {
                "................",
                "................",
                "................",
                "..Y....YY....Y..",
                "..YY..YYYY..YY..",
                "..YYY.YYYY.YYY..",
                "..YYYYYYYYYYYY..",
                "..YYYYYYYYYYYY..",
                "..YYYYYYYYYYYY..",
                "..YYYYYYYYYYYY..",
                "..YYYYYYYYYYYY..",
                "................",
                "..YYYYYYYYYYYY..",
                "..YYYYYYYYYYYY..",
                "................",
                "................",
            },
            [Achievements] = new[]
            {
                "................",
                "...YYYYYYYYYY...",
                ".YYYYYYYYYYYYYY.",
                ".Y.YYYYYYYYYY.Y.",
                ".Y.YYYYYYYYYY.Y.",
                ".Y.YYYYYYYYYY.Y.",
                "..YYYYYYYYYYYY..",
                "....YYYYYYYY....",
                ".....YYYYYY.....",
                ".......YY.......",
                ".......YY.......",
                ".......YY.......",
                ".....YYYYYY.....",
                "....YYYYYYYY....",
                "....YYYYYYYY....",
                "................",
            },
            [Radio] = new[]
            {
                "................",
                "...........W....",
                ".........WW.....",
                ".......WW.......",
                ".....WW.........",
                "..WWWWWWWWWWWW..",
                "..W..........W..",
                "..W.WWW..YYY.W..",
                "..W.W.W......W..",
                "..W.WWW..YYY.W..",
                "..W..........W..",
                "..W.WWW..YYY.W..",
                "..W..........W..",
                "..WWWWWWWWWWWW..",
                "................",
                "................",
            },
        };

        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out var sprite) && sprite != null) return sprite;
            // Procura em tudo da pasta: vale arquivo com o nome do ícone ou recorte com esse nome numa folha.
            foreach (var candidate in Resources.LoadAll<Sprite>(Folder))
                if (candidate != null && candidate.name == name) { sprite = candidate; break; }
            if (sprite == null && Drawings.TryGetValue(name, out var rows)) sprite = Draw(name, rows);
            cache[name] = sprite;
            return sprite;
        }

        private static Sprite Draw(string name, string[] rows)
        {
            int size = rows.Length;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Ícone provisório " + name,
                hideFlags = HideFlags.DontSave
            };
            var yellow = new Color(1f, 0.85f, 0.29f);
            for (int y = 0; y < size; y++)
            {
                string row = rows[size - 1 - y];
                for (int x = 0; x < size; x++)
                {
                    char c = x < row.Length ? row[x] : '.';
                    texture.SetPixel(x, y, c == 'W' ? Color.white : c == 'Y' ? yellow : Color.clear);
                }
            }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => cache.Clear();
    }
}
