using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Kareleri sürekli döndüren basit animasyon (ör. ocaktaki alev).
    /// Her kopya konumuna göre farklı karede başlar ki yan yana ocaklar aynı anda titremesin.
    /// </summary>
    public class SpriteLoop : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 10f;

        private int offset;

        public Sprite[] Frames => frames;
        public float Fps => fps;

        public void Configure(SpriteRenderer renderer, Sprite[] loopFrames, float framesPerSecond)
        {
            target = renderer;
            frames = loopFrames;
            fps = framesPerSecond;
            if (target != null && frames != null && frames.Length > 0)
                target.sprite = frames[0];
        }

        /// <summary>Verilen zamanda gösterilecek karenin sırası.</summary>
        public static int FrameAt(float time, float framesPerSecond, int count, int startOffset)
        {
            if (count <= 0)
                return 0;
            var index = Mathf.FloorToInt(Mathf.Max(0f, time) * framesPerSecond) + startOffset;
            return ((index % count) + count) % count;
        }

        private void Start()
        {
            var p = transform.position;
            offset = Mathf.Abs(Mathf.RoundToInt(p.x * 7f + p.y * 13f));
        }

        private void Update()
        {
            if (target == null || frames == null || frames.Length == 0)
                return;
            target.sprite = frames[FrameAt(Time.time, fps, frames.Length, offset)];
        }
    }
}
