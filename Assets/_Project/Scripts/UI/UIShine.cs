using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Arayüz parıltısı (SHA-194): görselin üstünden ara sıra çapraz bir ışık süzülür (Shards/UIShine). Bileşen, görselin
    /// köşelerine öğenin kendi alanındaki konumu (0..1), piksel boyunu ve fazı yazar (TEXCOORD1); böylece parıltı
    /// atlastaki sprite'larda da doğru yerde ve piksel adımlı. Birden çok görsel aynı alanı (reference) ve fazı paylaşınca
    /// tek parıltı hepsinin üstünden birlikte geçer (ör. Başla çerçevesi ve kılıçlar). Zaman ölçeksiz: menü duraklatılmış
    /// oyunda da parlar.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class UIShine : BaseMeshEffect
    {
        public const string MaterialPath = "Materials/UIShine";
        private static readonly int TimeId = Shader.PropertyToID("_ShineTime");
        private static Material shared;
        private static bool loaded;
        private static int lastTimeFrame = -1;

        [Tooltip("Parıltının ölçüldüğü alan (boşsa görselin kendi çizildiği alan).")]
        [SerializeField] private RectTransform reference;
        [Tooltip("Alanın çizim pikseli olarak boyu (0: görselin sprite'ından).")]
        [SerializeField] private Vector2 artPixels;
        [Tooltip("Döngüdeki yeri (0..1): aynı fazdakiler birlikte parlar.")]
        [SerializeField, Range(0f, 0.999f)] private float phase;

        private static readonly List<UIVertex> vertices = new List<UIVertex>();

        /// <summary>
        /// Görselde parıltıyı açar ya da kapatır. reference ve artPixels verilirse ortak alan (birlikte parlayan
        /// görseller); phase verilmezse rastgele (yan yana simgeler aynı anda parlamasın).
        /// </summary>
        public static UIShine Set(Graphic graphic, bool on, RectTransform reference = null, Vector2 artPixels = default,
            float? phase = null)
        {
            if (graphic == null)
                return null;
            var shine = graphic.GetComponent<UIShine>();
            if (!on)
            {
                if (shine != null && shine.enabled)
                    shine.enabled = false;
                return shine;
            }
            if (SharedMaterial == null)
                return null;
            if (shine == null)
            {
                shine = graphic.gameObject.AddComponent<UIShine>();
                shine.phase = phase ?? Random.value * 0.999f;
            }
            else if (phase.HasValue)
                shine.phase = phase.Value;
            shine.reference = reference;
            shine.artPixels = artPixels;
            shine.enabled = true;
            shine.Refresh();
            return shine;
        }

        private static Material SharedMaterial
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    shared = Resources.Load<Material>(MaterialPath);
                }
                return shared;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (graphic == null || SharedMaterial == null)
                return;
            graphic.material = SharedMaterial;
            var canvas = graphic.canvas;
            if (canvas != null)
                canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            Refresh();
        }

        protected override void OnDisable()
        {
            if (graphic != null && graphic.material == shared)
                graphic.material = null;
            base.OnDisable();
        }

        private void Refresh()
        {
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        private void Update()
        {
            if (lastTimeFrame == Time.frameCount)
                return;
            lastTimeFrame = Time.frameCount;
            Shader.SetGlobalFloat(TimeId, Time.unscaledTime);
        }

        public override void ModifyMesh(VertexHelper helper)
        {
            if (!IsActive() || helper.currentVertCount == 0)
                return;
            vertices.Clear();
            helper.GetUIVertexStream(vertices);
            Rect area;
            if (reference != null)
            {
                area = reference.rect;
            }
            else
            {
                // Görselin çizildiği alan (preserveAspect ile küçülmüş simge de tam kendi pikselleriyle).
                var min = new Vector2(float.MaxValue, float.MaxValue);
                var max = new Vector2(float.MinValue, float.MinValue);
                foreach (var v in vertices)
                {
                    min = Vector2.Min(min, v.position);
                    max = Vector2.Max(max, v.position);
                }
                area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
            if (area.width <= 0f || area.height <= 0f)
                return;
            var pixels = artPixels;
            if (pixels.x <= 0f || pixels.y <= 0f)
            {
                var sprite = graphic is Image image ? image.sprite : null;
                pixels = sprite != null ? sprite.rect.size : area.size;
            }
            var toReference = reference != null ? (Matrix4x4?)(reference.worldToLocalMatrix * transform.localToWorldMatrix) : null;
            var z = Mathf.Max(1f, Mathf.Round(pixels.x)) + Mathf.Clamp(phase, 0f, 0.999f);
            var w = Mathf.Max(1f, Mathf.Round(pixels.y));
            for (var i = 0; i < vertices.Count; i++)
            {
                var v = vertices[i];
                Vector2 p = toReference.HasValue ? (Vector2)toReference.Value.MultiplyPoint3x4(v.position) : (Vector2)v.position;
                v.uv1 = new Vector4((p.x - area.xMin) / area.width, (p.y - area.yMin) / area.height, z, w);
                vertices[i] = v;
            }
            helper.Clear();
            helper.AddUIVertexTriangleStream(vertices);
        }
    }
}
