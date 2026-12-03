namespace MegaPunch
{
    public class MegaPunchConfiguration
    {
        public bool Enabled { get; set; } = true;
        public string Permission { get; set; } = "";
        public PunchAbility DefaultAbility { get; set; } = PunchAbility.Boulder;
        public float CooldownSeconds { get; set; } = 2.0f;
        public byte StaminaCost { get; set; } = 20;
        public float ThrowForce { get; set; } = 1500.0f;
        public float BoulderScale { get; set; } = 1.75f;
        public float BoulderLifetime { get; set; } = 8.0f;
        public bool RequireEmptyHands { get; set; } = true;

        // Boulder Damage
        public float BoulderRadius { get; set; } = 5.0f;
        public float BoulderPlayerDamage { get; set; } = 65.0f;
        public float BoulderZombieDamage { get; set; } = 180.0f;
        public float BoulderBarricadeDamage { get; set; } = 250.0f;
        public float BoulderVehicleDamage { get; set; } = 200.0f;

        // Acid Damage
        public float AcidRadius { get; set; } = 4.0f;
        public float AcidPlayerDamage { get; set; } = 35.0f;
        public float AcidZombieDamage { get; set; } = 90.0f;
        public float AcidBarricadeDamage { get; set; } = 50.0f;
        public float AcidVehicleDamage { get; set; } = 50.0f;

        // Spark (Lightning) Damage
        public float SparkRadius { get; set; } = 5.0f;
        public float SparkPlayerDamage { get; set; } = 45.0f;
        public float SparkZombieDamage { get; set; } = 140.0f;
        public float SparkBarricadeDamage { get; set; } = 100.0f;
        public float SparkVehicleDamage { get; set; } = 250.0f;

        // Stomp Damage
        public float StompRadius { get; set; } = 10.0f;
        public float StompPlayerDamage { get; set; } = 55.0f;
        public float StompZombieDamage { get; set; } = 160.0f;
        public float StompBarricadeDamage { get; set; } = 400.0f;
        public float StompVehicleDamage { get; set; } = 250.0f;
    }
}
