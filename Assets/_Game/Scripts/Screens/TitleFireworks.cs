using System.Collections;
using Immersive.Audio.Authoring;
using Immersive.Audio.Unity.Hosts;
using UnityEngine;
using UnityEngine.UI;

namespace FutebolDeBotao
{
    /// <summary>
    /// Fogos da Abertura (e do título no fim do torneio/liga, com as cores do time): de tempos em tempos (sorteado) um foguete sobe de baixo da tela num x aleatório, com um rastro
    /// curto, e estoura numa altura sorteada com a animação da folha dos fogos do gol (Resources/Efeitos/Fogos_Sheet),
    /// tingida com uma cor viva aleatória. Às vezes saem dois. Ficam numa camada por cima de tudo (sem receber toque). O som dos fogos toca mais baixo que na partida (sem o cue, fica sem som).
    /// </summary>
    public sealed class TitleFireworks : MonoBehaviour
    {
        private const string SheetPath = "Efeitos/Fogos_Sheet";
        /// <summary>Altura (em pixels da arte, contando de cima) onde o fogo estoura.</summary>
        private const float BurstPixelFromTop = 28f;
        private const float FrameSeconds = 0.07f;
        /// <summary>
        /// Os primeiros quadros da folha são o foguete subindo (o risco). Aqui eles sobem a tela inteira, em ciclo, e o
        /// estouro começa depois deles. Ponta do risco em cada um (pixels a partir de cima, da folha atual).
        /// </summary>
        private static readonly float[] RocketTipFromTop = { 55f, 41f, 27f };

        [SerializeField] private AudioSfxCueAsset sound;
        [SerializeField, Min(0.1f)] private float minInterval = 0.6f;
        [SerializeField, Min(0.1f)] private float maxInterval = 2f;
        [Tooltip("Chance de sair um segundo foguete junto.")]
        [SerializeField, Range(0f, 1f)] private float pairChance = 0.3f;
        [Tooltip("Tamanho do estouro na tela (unidades da UI; a tela de referência tem 720 de largura).")]
        [SerializeField] private float burstSize = 240f;
        [SerializeField] private float riseSeconds = 0.9f;
        [Tooltip("Volume do som em relação ao da partida.")]
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

        private RectTransform layer;
        private Sprite[] frames;
        private Sprite[] rocketFrames;
        private float frameSize;
        private float pivotY;
        private float wait = 0.3f;
        private AudioRuntimeHost host;

        /// <summary>Cores sorteadas para cada fogo; vazio = uma cor viva qualquer.</summary>
        public Color[] Colors { get; set; }

        public void Configure(AudioSfxCueAsset fireworksSound) => sound = fireworksSound;

        private void Start()
        {
            if (!Load()) return;
            // Camada esticada na tela toda, por cima de tudo (o que estoura atrás do logo também aparece).
            var go = new GameObject("Fogos", typeof(RectTransform));
            layer = (RectTransform)go.transform;
            layer.SetParent(transform, false);
            UiKit.Stretch(layer);
            layer.SetAsLastSibling();
        }

        private void Update()
        {
            if (layer == null) return;
            // A camada fica sempre por cima (telas que criam filhos depois, como o fim do torneio).
            if (layer.GetSiblingIndex() != transform.childCount - 1) layer.SetAsLastSibling();
            wait -= Time.unscaledDeltaTime;
            if (wait > 0f) return;
            wait = Random.Range(minInterval, maxInterval);
            StartCoroutine(Launch(0f));
            if (Random.value < pairChance) StartCoroutine(Launch(Random.Range(0.1f, 0.35f)));
        }

        private IEnumerator Launch(float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var area = layer.rect;
            var color = Colors != null && Colors.Length > 0
                ? Colors[Random.Range(0, Colors.Length)]
                : Color.HSVToRGB(Random.value, Random.Range(0.65f, 0.9f), 1f);
            float x = Random.Range(area.xMin + burstSize * 0.4f, area.xMax - burstSize * 0.4f);
            float burstY = Mathf.Lerp(area.yMin, area.yMax, Random.Range(0.45f, 0.85f));
            var start = new Vector2(x + Random.Range(-40f, 40f), area.yMin - 20f);
            var end = new Vector2(x, burstY);

            // Subida: o risco da folha (os quadros do foguete em ciclo), com a ponta no ponto que sobe.
            var rocket = CreateImage("Foguete", Vector2.one * burstSize, color);
            rocket.rectTransform.localRotation = Quaternion.FromToRotation(Vector3.up, end - start);
            // O som dos fogos foi feito para tocar quando a folha começa (foguete subindo os quadros iniciais e estouro):
            // toca esse tanto antes do fim da subida, para o estouro do som bater com o da tela.
            float soundAt = Mathf.Max(0f, riseSeconds - RocketTipFromTop.Length * FrameSeconds);
            bool played = false;
            for (float t = 0f; t < riseSeconds; t += Time.unscaledDeltaTime)
            {
                if (!played && t >= soundAt)
                {
                    played = true;
                    PlaySound();
                }
                int index = Mathf.FloorToInt(t / FrameSeconds) % rocketFrames.Length;
                rocket.sprite = rocketFrames[index];
                rocket.rectTransform.pivot = new Vector2(0.5f, (frameSize - RocketTipFromTop[index]) / frameSize);
                float k = 1f - (1f - t / riseSeconds) * (1f - t / riseSeconds);
                rocket.rectTransform.anchoredPosition = Vector2.Lerp(start, end, k);
                yield return null;
            }
            Destroy(rocket.gameObject);
            if (!played) PlaySound();

            // Estouro: a animação da folha, com o ponto do estouro no fim da subida.
            var burst = CreateImage("Estouro", Vector2.one * burstSize, color);
            burst.rectTransform.pivot = new Vector2(0.5f, pivotY);
            burst.rectTransform.anchoredPosition = end;
            foreach (var frame in frames)
            {
                burst.sprite = frame;
                yield return new WaitForSecondsRealtime(FrameSeconds);
            }
            Destroy(burst.gameObject);
        }

        private Image CreateImage(string objectName, Vector2 size, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(layer, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void PlaySound()
        {
            if (sound == null || GameVolume.EffectsMuted) return;
            if (host == null) host = FindAnyObjectByType<AudioRuntimeHost>();
            if (host == null) return;
            var result = host.PlaySfx(sound);
            GameVolume.ApplyToEffect(result);
            if (result.Succeeded && result.Handle is Component handle && handle != null && handle.TryGetComponent(out AudioSource source))
                source.volume *= volume;
        }

        private bool Load()
        {
            var sheet = Resources.Load<Texture2D>(SheetPath);
            if (sheet == null) return false;
            sheet.filterMode = FilterMode.Point;
            int size = sheet.height;
            int total = size > 0 ? sheet.width / size : 0;
            int skip = total > RocketTipFromTop.Length ? RocketTipFromTop.Length : 0;
            if (skip == 0) return false;
            frameSize = size;
            rocketFrames = new Sprite[skip];
            for (int i = 0; i < skip; i++)
            {
                rocketFrames[i] = Sprite.Create(sheet, new Rect(i * size, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
                rocketFrames[i].hideFlags = HideFlags.DontSave;
            }
            int count = total - skip;
            if (count <= 0) return false;
            pivotY = (size - BurstPixelFromTop) / size;
            frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = Sprite.Create(sheet, new Rect((i + skip) * size, 0f, size, size), new Vector2(0.5f, pivotY), 32f);
                frames[i].hideFlags = HideFlags.DontSave;
            }
            return true;
        }
    }
}
