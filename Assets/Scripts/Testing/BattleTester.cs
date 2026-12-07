using UnityEngine;
using UnityEngine.InputSystem;
using ArcaneTowers.Core;
using ArcaneTowers.Towers;

namespace ArcaneTowers.Testing
{
    /// <summary>
    /// Тестові гарячі клавіші для швидкої перевірки механік під час розробки й захисту.
    /// Працюють ТІЛЬКИ в режимах Development / Testing і захищені директивою #if UNITY_EDITOR || DEBUG.
    /// </summary>
    public class BattleTester : MonoBehaviour
    {
        private void Update()
        {
#if UNITY_EDITOR || DEBUG
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsBattleActive)
                return;

            if (gm.EnvironmentMode == AppEnvironmentMode.Production)
                return;

            Keyboard kb = Keyboard.current;
            if (kb == null)
                return;

            // F1: додати +5 еліксиру гравцю
            if (kb.f1Key.wasPressedThisFrame)
            {
                gm.PlayerMana.AddMana(5f);
                Debug.Log("[Testing] +5 еліксиру гравцю");
            }

            // F2: примусово увімкнути 2x Еліксир
            if (kb.f2Key.wasPressedThisFrame)
            {
                gm.ActivateDoubleElixir();
                Debug.Log("[Testing] Активовано 2X Еліксир");
            }

            // F3: знищити ліву ворожу Вежу Принцеси (перевірка pocket-зони та пробудження Короля)
            if (kb.f3Key.wasPressedThisFrame)
            {
                TowerController leftRed = BattleRegistry.Instance?.GetTower(Team.Red, TowerKind.PrincessLeft);
                if (leftRed != null && leftRed.IsAlive)
                {
                    leftRed.TakeDamage(leftRed.CurrentHealth + 10f);
                    Debug.Log("[Testing] Знищено ліву ворожу Вежу Принцеси");
                }
            }

            // F4: завдати 1000 урону ворожому Королю (перевірка пробудження та GameOver)
            if (kb.f4Key.wasPressedThisFrame)
            {
                TowerController redKing = BattleRegistry.Instance?.GetTower(Team.Red, TowerKind.King);
                if (redKing != null && redKing.IsAlive)
                {
                    redKing.TakeDamage(1000f);
                    Debug.Log("[Testing] -1000 HP ворожому Королю");
                }
            }
#endif
        }
    }
}
