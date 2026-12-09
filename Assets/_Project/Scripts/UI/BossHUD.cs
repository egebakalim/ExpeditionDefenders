using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BossHUD : MonoBehaviour
{
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text bossName;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text announcement;
    [SerializeField] private Image fill;
    [SerializeField] private GameObject thresholdMarkers;
    private EnemyHealth boundHealth;
    private EnemyMovement boundMovement;
    private uint life;
    private float announcementRemaining;
    public EnemyHealth BoundHealth => boundHealth;

    private void OnEnable()
    {
        Clear();
        spawner.BossSpawned += Bind; spawner.BossReturned += Returned;
        gameManager.OnStateChanged += StateChanged;
        if (spawner.ActiveBoss != null) Bind(spawner.ActiveBoss, spawner.ActiveBossDefinition);
    }
    private void OnDisable()
    {
        if (spawner != null) { spawner.BossSpawned -= Bind; spawner.BossReturned -= Returned; }
        if (gameManager != null) gameManager.OnStateChanged -= StateChanged;
        Clear();
    }
    private void Bind(EnemyMovement enemy, BossDefinition definition)
    {
        Clear();
        if (enemy == null || definition == null || gameManager.CurrentState != GameState.Playing) return;
        boundMovement = enemy; boundHealth = enemy.GetComponent<EnemyHealth>(); life = boundHealth.LifeVersion;
        boundHealth.OnHealthChanged += Changed;
        bossName.text = definition.EnemyData.EnemyName.Trim().ToUpperInvariant();
        thresholdMarkers.SetActive(definition.Ability == BossAbilityType.HealthThresholdSummon);
        fill.color = definition.Ability == BossAbilityType.HealthThresholdSummon
            ? new Color(.68f, .35f, .91f) : new Color(.84f, .36f, .22f);
        announcement.text = bossName.text + " APPROACHES";
        announcement.gameObject.SetActive(true); announcementRemaining = 2;
        panel.SetActive(true); Changed(boundHealth);
    }
    private void Changed(EnemyHealth source)
    {
        if (source != boundHealth || source.LifeVersion != life || source.IsDead || !source.gameObject.activeInHierarchy)
        { Clear(); return; }
        healthText.SetText("{0:0} / {1:0}", source.CurrentHealth, source.MaxHealth);
        fill.fillAmount = source.HealthPercentage;
    }
    private void Returned(EnemyMovement enemy) { if (enemy == boundMovement) Clear(); }
    private void StateChanged(GameState state) { if (state != GameState.Playing) Clear(); }
    private void Update()
    {
        // No text polling: only a lifetime safety guard and a two-second scaled announcement.
        if (panel.activeSelf && (boundHealth == null || !boundHealth.gameObject.activeInHierarchy || boundHealth.LifeVersion != life)) Clear();
        if (announcementRemaining <= 0 || Time.deltaTime <= 0) return;
        announcementRemaining -= Time.deltaTime;
        if (announcementRemaining <= 0) announcement.gameObject.SetActive(false);
    }
    private void Clear()
    {
        if (boundHealth != null) boundHealth.OnHealthChanged -= Changed;
        boundHealth = null; boundMovement = null; life = 0; announcementRemaining = 0;
        panel.SetActive(false); announcement.gameObject.SetActive(false);
    }
}
