using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sol üstte, yükseltme simgelerinin altında oyuncunun laneti: "Lanet: Kırılganlık (Alınan hasar +%30) · 3 bölüm" mor.
    /// Lanet yokken gizli.
    /// </summary>
    public class CurseLabel : MonoBehaviour
    {
        [SerializeField] private PlayerCurse curse;
        [SerializeField] private Text label;

        public string Text => label != null && label.gameObject.activeSelf ? label.text : string.Empty;

        public static string Format(CurseId id, int roomsLeft) =>
            $"<color=#B07CFF>{Core.Localization.Loc.Format("hud.curse", PlayerCurse.NameOf(id))}</color> ({PlayerCurse.DescriptionOf(id)}) · " +
            Core.Localization.Loc.Format("hud.curse_rooms", roomsLeft);

        public void Bind(PlayerCurse playerCurse, Text text)
        {
            if (isActiveAndEnabled)
                Unsubscribe();
            curse = playerCurse;
            label = text;
            if (isActiveAndEnabled)
                Subscribe();
            else
                Show();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (curse != null)
                curse.Changed += Show;
            Show();
        }

        private void Unsubscribe()
        {
            if (curse != null)
                curse.Changed -= Show;
        }

        private void Show()
        {
            if (label == null)
                return;
            var cursed = curse != null && curse.IsCursed;
            label.gameObject.SetActive(cursed);
            if (cursed)
                label.text = Format(curse.Current, curse.RoomsLeft);
        }
    }
}
