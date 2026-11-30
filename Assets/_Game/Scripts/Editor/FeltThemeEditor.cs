using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FutebolDeBotao.Editor
{
    /// <summary>
    /// Inspector do feltro: os campos de sempre e a prévia do campo pintado como na Partida (fileiras com o tile e as
    /// cores, meia fileira do Meio a meio, marcações na cor delas) e, se quiser, uma mesa em volta com a cor de trave.
    /// </summary>
    [CustomEditor(typeof(FeltTheme))]
    [CanEditMultipleObjects]
    public sealed class FeltThemeEditor : UnityEditor.Editor
    {
        private const string MarksPath = "Assets/_Game/Art/Campo/Field_Marks.png";
        private const float MaxCell = 24f;
        private static readonly Color Background = new(0.12f, 0.12f, 0.14f);

        private int tableIndex;
        private int colorIndex;

        public override void OnInspectorGUI()
        {
            PaletteMaskInspector.Draw(serializedObject, nameof(FeltTheme.goalColors));
            if (targets.Length > 1) return;

            var felt = (FeltTheme)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Prévia", EditorStyles.boldLabel);
            var art = FeltArt.Load();
            var tileSprite = art != null ? art.GetSprite(felt.tile) : null;
            if (tileSprite == null)
            {
                EditorGUILayout.HelpBox("Sem o tile deste tipo na arte dos feltros (Resources/" + FeltArt.ResourcePath + ").", MessageType.Info);
                return;
            }

            // Mesa em volta (opcional) e cor das traves.
            var tables = TableTheme.All();
            var tableNames = new string[tables.Length + 1];
            tableNames[0] = "Nenhuma";
            for (int i = 0; i < tables.Length; i++) tableNames[i + 1] = tables[i].displayName;
            tableIndex = EditorGUILayout.Popup("Mesa", Mathf.Clamp(tableIndex, 0, tables.Length), tableNames);
            var table = tableIndex > 0 ? tables[tableIndex - 1] : null;
            var palette = ColorPalette.Load();
            if (table != null && palette.Count > 0)
            {
                var names = new string[palette.Count];
                for (int i = 0; i < palette.Count; i++) names[i] = palette.colors[i]?.name ?? "?";
                colorIndex = EditorGUILayout.Popup("Cor da trave", Mathf.Clamp(colorIndex, 0, palette.Count - 1), names);
                if (felt.goalColors != null && felt.goalColors.Length > 0 && !felt.AcceptsGoal(names[colorIndex]))
                    EditorGUILayout.HelpBox("Esta cor não está nas Goal Colors do feltro: na partida ela não é sorteada com ele.", MessageType.None);
            }

            // Campo 7 x 11 + uma fileira em cada ponta; com mesa, mais as placas e o fundo dos gols.
            int fieldRows = Mathf.RoundToInt(FieldLayout.Height);
            float halfColumns = FieldLayout.HalfWidth + 1f, halfRows = FieldLayout.HalfHeight + (table != null ? 2f : 1f);
            float columns = halfColumns * 2f, rows = halfRows * 2f;
            float width = EditorGUIUtility.currentViewWidth - 40f;
            float cell = Mathf.Max(4f, Mathf.Min(MaxCell, Mathf.Floor(width / columns)));
            var area = GUILayoutUtility.GetRect(columns * cell, rows * cell, GUILayout.ExpandWidth(false));
            area.x += Mathf.Max(0f, (width - columns * cell) * 0.5f);
            area.size = new Vector2(columns * cell, rows * cell);
            if (Event.current.type != EventType.Repaint) return;

            EditorGUI.DrawRect(area, Background);
            Rect Cell(float x, float y, float w = 1f, float h = 1f) =>
                new(area.x + (x - w * 0.5f + halfColumns) * cell, area.y + (halfRows - y - h * 0.5f) * cell, w * cell, h * cell);

            // Fileiras de baixo para cima, como a TableArt: a de fora de cada ponta repete a cor da ponta.
            for (int row = -1; row <= fieldRows; row++)
            {
                int inside = Mathf.Clamp(row, 0, fieldRows - 1);
                var color = felt.RowColor(inside, fieldRows);
                float y = -FieldLayout.HalfHeight + 0.5f + row;
                for (float x = -halfColumns + 0.5f; x < halfColumns; x += 1f)
                    TableThemeEditor.DrawPiece(new TableTheme.Piece(tileSprite, Vector2.zero, 0f, false, color, TableTheme.PieceKind.Board), Cell(x, y));
            }
            if (felt.SplitsMiddleRow(fieldRows))
            {
                float y = -FieldLayout.HalfHeight + fieldRows / 2 + 0.75f;
                for (float x = -halfColumns + 0.5f; x < halfColumns; x += 1f)
                    DrawSprite(tileSprite, Cell(x, y, 1f, 0.5f), felt.secondary, upperHalf: true);
            }

            var marks = AssetDatabase.LoadAssetAtPath<Sprite>(MarksPath);
            if (marks != null) DrawSprite(marks, Cell(0f, 0f, FieldLayout.Width, FieldLayout.Height), felt.marks, false);

            if (table == null || !table.HasBoards) return;
            var pieces = table.Boards(false, colorIndex, 0);
            pieces.AddRange(table.Goals(false, colorIndex));
            foreach (var kind in new[] { TableTheme.PieceKind.Net, TableTheme.PieceKind.Board, TableTheme.PieceKind.BoardColor, TableTheme.PieceKind.Frame })
                foreach (var piece in pieces)
                    if (piece.Kind == kind) TableThemeEditor.DrawPiece(piece, Cell(piece.Position.x, piece.Position.y));
        }

        /// <summary>Desenha o sprite (ou só a metade de cima dele) no retângulo, com a cor.</summary>
        private static void DrawSprite(Sprite sprite, Rect rect, Color color, bool upperHalf)
        {
            var texture = sprite.texture;
            if (texture == null) return;
            var source = sprite.packed ? sprite.textureRect : sprite.rect;
            if (upperHalf) source = new Rect(source.x, source.y + source.height * 0.5f, source.width, source.height * 0.5f);
            var coords = new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height);
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(rect, texture, coords, true);
            GUI.color = previous;
        }
    }
}
