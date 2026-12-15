using System;
using ShardsOfTheRealm.Generation;
using Unity.Cinemachine;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Bir zindan bölümünü kurar: haritayı üretir ve çizer, oyuncuyu başlangıca,
    /// çıkış kapısını çıkışa koyar. Çıkışa ulaşılınca ExitReached olayını yayar.
    /// </summary>
    public class DungeonLevel : MonoBehaviour
    {
        [SerializeField] private MapTilePainter painter;
        [SerializeField] private Transform player;
        [SerializeField] private ExitPortal exitPortal;
        [SerializeField] private CinemachineCamera followCamera;

        [SerializeField] private long seed = 12345;
        [SerializeField] private GenerationSettings settings = new GenerationSettings();
        [SerializeField] private bool buildOnStart = true;

        public event Action<MapData> LevelBuilt;
        public event Action ExitReached;

        public MapData CurrentMap { get; private set; }
        public MapTilePainter Painter => painter;
        public Transform Player => player;
        public ExitPortal Exit => exitPortal;
        public CinemachineCamera FollowCamera => followCamera;
        public GenerationSettings Settings => settings;

        public ulong Seed
        {
            get => unchecked((ulong)seed);
            set => seed = unchecked((long)value);
        }

        public void Configure(MapTilePainter mapPainter, Transform playerTransform, ExitPortal exit, CinemachineCamera followCam, bool buildAtStart = true)
        {
            if (isActiveAndEnabled && exitPortal != null)
                exitPortal.Reached -= OnExitReached;

            painter = mapPainter;
            player = playerTransform;
            exitPortal = exit;
            followCamera = followCam;
            buildOnStart = buildAtStart;

            if (isActiveAndEnabled && exitPortal != null)
                exitPortal.Reached += OnExitReached;
        }

        /// <summary>Sonraki Build'lerde kullanılacak üretim ayarları (kopyası saklanır).</summary>
        public void ApplySettings(GenerationSettings generationSettings)
        {
            settings = generationSettings?.Clone() ?? new GenerationSettings();
        }

        /// <summary>Verilen seed ile bölümü baştan kurar.</summary>
        public MapData Build(ulong mapSeed)
        {
            if (painter == null)
                throw new InvalidOperationException("DungeonLevel: MapTilePainter atanmamış.");

            // Telefonda küçük, 2 odalı, dalsız bölüm (SHA-238); kayıtlı ayarlar PC hâlinde kalır.
            var generation = Core.MobileTuning.Active ? MobileLayout.Shape(settings) : settings;
            return Build(MapGenerator.Generate(mapSeed, generation), mapSeed);
        }

        /// <summary>Hazır bir haritayı kurar (ör. boss arenası).</summary>
        public MapData Build(MapData map, ulong mapSeed)
        {
            if (painter == null)
                throw new InvalidOperationException("DungeonLevel: MapTilePainter atanmamış.");

            Seed = mapSeed;
            CurrentMap = map;
            painter.Paint(CurrentMap);

            if (player != null)
                Teleport(player, painter.CellCenter(CurrentMap.Start));

            if (exitPortal != null)
            {
                exitPortal.transform.position = painter.CellCenter(CurrentMap.Exit);
                exitPortal.ResetPortal();
            }

            // Kamera haritanın öbür ucundan kayarak gelmesin, oyuncuya anında geçsin.
            if (followCamera != null)
                followCamera.PreviousStateIsValid = false;

            Physics2D.SyncTransforms();
            LevelBuilt?.Invoke(CurrentMap);
            return CurrentMap;
        }

        private static void Teleport(Transform target, Vector3 position)
        {
            target.position = position;
            if (target.TryGetComponent(out Rigidbody2D body))
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }
        }

        private void OnEnable()
        {
            if (exitPortal != null)
                exitPortal.Reached += OnExitReached;
        }

        private void OnDisable()
        {
            if (exitPortal != null)
                exitPortal.Reached -= OnExitReached;
        }

        private void Start()
        {
            if (buildOnStart)
                Build(Seed);
        }

        private void OnExitReached()
        {
            Debug.Log($"Çıkışa ulaşıldı (seed {Seed})");
            ExitReached?.Invoke();
        }
    }
}
