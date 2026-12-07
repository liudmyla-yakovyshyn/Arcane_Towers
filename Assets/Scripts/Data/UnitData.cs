using UnityEngine;
using ArcaneTowers.Core;

namespace ArcaneTowers.Data
{
    [CreateAssetMenu(fileName = "UnitData", menuName = "Arcane Towers/Unit Data")]
    public class UnitData : ScriptableObject
    {
        [Header("Ідентифікація")]
        [SerializeField] private UnitArchetype archetype;
        [SerializeField] private string displayName = "Воїн";

        [Header("Основні характеристики")]
        [SerializeField] private float maxHealth = 580f;
        [SerializeField] private float attackDamage = 80f;
        [SerializeField] private float attackInterval = 1.1f;
        [SerializeField] private float moveSpeed = 1.9f;
        [SerializeField] private float detectionRadius = 4.4f;
        [SerializeField] private float attackRange = 0.88f;
        [SerializeField] private float collisionRadius = 0.40f;

        [Header("Тип та допустимі цілі")]
        [SerializeField] private TargetDomain targetDomain = TargetDomain.GroundOnly;
        [SerializeField] private bool isFlying = false;
        [SerializeField] private bool isBuilding = false;
        [SerializeField] private bool isPassiveEgg = false;

        [Header("Дальній бій та сплеш")]
        [SerializeField] private ProjectileKind projectileKind = ProjectileKind.None;
        [SerializeField] private float projectileSpeed = 11f;
        [SerializeField] private float splashRadius = 0f;

        [Header("Унікальна механіка: Таранний Розгін (Charge x2)")]
        [SerializeField] private bool canCharge = false;
        [SerializeField] private float chargeTriggerSeconds = 1.35f;
        [SerializeField] private float chargeSpeedMultiplier = 1.75f;
        [SerializeField] private float chargeDamageMultiplier = 2.0f;

        [Header("Унікальна механіка: Відродження Фенікса з Яйця")]
        [SerializeField] private UnitData deathSpawnUnit;   // У першого Фенікса -> Unit_PhoenixEgg
        [SerializeField] private UnitData hatchRebornUnit;  // У Яйця -> Unit_PhoenixReborn
        [SerializeField] private float hatchDelaySeconds = 2.6f;

        [Header("Унікальна механіка: Посмертний вибух (Голем)")]
        [SerializeField] private float deathExplosionDamage = 0f;
        [SerializeField] private float deathExplosionRadius = 1.6f;

        [Header("Візуал 2.5D")]
        [SerializeField] private Sprite blueSprite;
        [SerializeField] private Sprite redSprite;
        [SerializeField] private float visualScale = 0.82f;

        public UnitArchetype Archetype => archetype;
        public string DisplayName => displayName;
        public float MaxHealth => maxHealth;
        public float AttackDamage => attackDamage;
        public float AttackInterval => attackInterval;
        public float MoveSpeed => moveSpeed;
        public float DetectionRadius => detectionRadius;
        public float AttackRange => attackRange;
        public float CollisionRadius => collisionRadius;
        public TargetDomain TargetDomain => targetDomain;
        public bool IsFlying => isFlying;
        public bool IsBuilding => isBuilding;
        public bool IsPassiveEgg => isPassiveEgg;
        public ProjectileKind ProjectileKind => projectileKind;
        public float ProjectileSpeed => projectileSpeed;
        public float SplashRadius => splashRadius;

        public bool CanCharge => canCharge;
        public float ChargeTriggerSeconds => chargeTriggerSeconds;
        public float ChargeSpeedMultiplier => chargeSpeedMultiplier;
        public float ChargeDamageMultiplier => chargeDamageMultiplier;

        public UnitData DeathSpawnUnit => deathSpawnUnit;
        public UnitData HatchRebornUnit => hatchRebornUnit;
        public float HatchDelaySeconds => hatchDelaySeconds;

        public float DeathExplosionDamage => deathExplosionDamage;
        public float DeathExplosionRadius => deathExplosionRadius;
        public float VisualScale => visualScale;

        public Sprite GetBodySprite(Team team) => team == Team.Blue ? blueSprite : redSprite;

        public void SetEditorValues(
            UnitArchetype arch, string title, float hp, float dmg, float interval,
            float speed, float detect, float range, float radius,
            TargetDomain domain, bool flying,
            ProjectileKind proj, float projSpeed, float splash,
            Sprite blue, Sprite red, float scale,
            bool charge = false, float chargeSec = 1.35f, float chargeSpdMult = 1.75f, float chargeDmgMult = 2f,
            bool passiveEgg = false, UnitData onDeathSpawn = null, UnitData onHatchSpawn = null, float hatchDelay = 2.6f,
            float deathDmg = 0f, float deathRad = 1.6f)
        {
            archetype = arch;
            displayName = title;
            maxHealth = hp;
            attackDamage = dmg;
            attackInterval = interval;
            moveSpeed = passiveEgg ? 0f : speed;
            detectionRadius = detect;
            attackRange = range;
            collisionRadius = radius;
            targetDomain = domain;
            isFlying = flying;
            isBuilding = false;
            isPassiveEgg = passiveEgg;
            projectileKind = proj;
            projectileSpeed = projSpeed;
            splashRadius = splash;
            blueSprite = blue;
            redSprite = red;
            visualScale = scale;

            canCharge = charge;
            chargeTriggerSeconds = chargeSec;
            chargeSpeedMultiplier = chargeSpdMult;
            chargeDamageMultiplier = chargeDmgMult;

            deathSpawnUnit = onDeathSpawn;
            hatchRebornUnit = onHatchSpawn;
            hatchDelaySeconds = hatchDelay;

            deathExplosionDamage = deathDmg;
            deathExplosionRadius = deathRad;
            OnValidate();
        }

        private void OnValidate()
        {
            maxHealth = Mathf.Max(10f, maxHealth);
            attackDamage = Mathf.Max(0f, attackDamage);
            attackInterval = Mathf.Max(0.2f, attackInterval);
            moveSpeed = (isBuilding || isPassiveEgg) ? 0f : Mathf.Max(0.2f, moveSpeed);
            detectionRadius = Mathf.Max(1.0f, detectionRadius);
            attackRange = Mathf.Max(0.4f, attackRange);
            collisionRadius = Mathf.Clamp(collisionRadius, 0.22f, 1.2f);
            projectileSpeed = Mathf.Max(2f, projectileSpeed);
            splashRadius = Mathf.Max(0f, splashRadius);
            visualScale = Mathf.Clamp(visualScale, 0.35f, 2.0f);
            hatchDelaySeconds = Mathf.Max(0.8f, hatchDelaySeconds);
        }
    }
}
