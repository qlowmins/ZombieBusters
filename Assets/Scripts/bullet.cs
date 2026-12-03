using UnityEngine;

public class bullet : MonoBehaviour
{
    public GameObject myBullet;
    public Transform bulletPosition;

    [SerializeField] private WaveOneLoadout loadout;
    [SerializeField] private Camera aimCamera;
    [SerializeField] private LineRenderer tracer;
    [SerializeField] private MeshFilter gunMesh;
    [SerializeField] private Mesh heavyPistolMesh;
    [SerializeField] private Material heavyPistolMaterial;
    [SerializeField] private Mesh shotgunMesh;
    [SerializeField] private Material shotgunMaterial;

    private float hideTracerAt;
    private float nextShotgunShot;
    private Mesh starterPistolMesh;
    private Material starterPistolMaterial;
    private MeshRenderer gunRenderer;
    private Vector3 pistolPosition;
    private Vector3 pistolScale;

    private void Start()
    {
        if (loadout != null)
        {
            gunRenderer = gunMesh.GetComponent<MeshRenderer>();
            starterPistolMesh = gunMesh.sharedMesh;
            starterPistolMaterial = gunRenderer.sharedMaterial;
            pistolPosition = gunMesh.transform.localPosition;
            pistolScale = gunMesh.transform.localScale;
            loadout.WeaponSwitched += ShowWeapon;
            ShowWeapon(loadout.EquippedWeapon);
        }
    }

    private void OnDestroy()
    {
        if (loadout != null)
        {
            loadout.WeaponSwitched -= ShowWeapon;
        }
    }

    private void ShowWeapon(WeaponId weapon)
    {
        bool shotgun = weapon == WeaponId.Shotgun;
        gunMesh.transform.localPosition = shotgun ? pistolPosition + new Vector3(0f, 0f, 0.65f) : pistolPosition;
        gunMesh.transform.localScale = shotgun ? pistolScale * 0.65f : pistolScale;
        switch (weapon)
        {
            case WeaponId.HeavyPistol:
                gunMesh.sharedMesh = heavyPistolMesh;
                gunRenderer.sharedMaterial = heavyPistolMaterial;
                break;
            case WeaponId.Shotgun:
                gunMesh.sharedMesh = shotgunMesh;
                gunRenderer.sharedMaterial = shotgunMaterial;
                break;
            default:
                gunMesh.sharedMesh = starterPistolMesh;
                gunRenderer.sharedMaterial = starterPistolMaterial;
                break;
        }
    }

    private void Update()
    {
        if (tracer != null && tracer.enabled && Time.time >= hideTracerAt)
        {
            tracer.enabled = false;
        }

        if (Input.GetMouseButtonDown(0))
        {
            TryFire();
        }
    }

    public bool TryFire()
    {
        if (WavePause.BlocksGameplayInput)
        {
            return false;
        }

        if (loadout == null)
        {
            Instantiate(myBullet, bulletPosition.position, bulletPosition.rotation);
            return true;
        }

        WeaponSpec spec = WeaponCatalog.Get(loadout.EquippedWeapon);
        bool shotgun = spec.Pellets > 1;
        if ((shotgun && Time.time < nextShotgunShot) || !loadout.TrySpendRound())
        {
            return false;
        }

        Ray aim = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        float range = shotgun ? 24f : 80f;
        int damage = loadout.ShotDamage;
        Vector3 end = Hit(aim, range, damage);
        if (shotgun)
        {
            nextShotgunShot = Time.time + 0.65f;
            Transform cameraTransform = aimCamera.transform;
            int outerPellets = spec.Pellets - 1;
            const float spread = 0.06f;
            for (int i = 0; i < outerPellets; i++)
            {
                float angle = i * (2f * Mathf.PI / outerPellets);
                Vector3 offset = cameraTransform.right * Mathf.Cos(angle) + cameraTransform.up * Mathf.Sin(angle);
                Hit(new Ray(aim.origin, aim.direction + offset * spread), range, damage);
            }
        }

        tracer.SetPosition(0, aimCamera.ViewportToWorldPoint(new Vector3(0.36f, 0.38f, 0.65f)));
        tracer.SetPosition(1, end);
        tracer.enabled = true;
        hideTracerAt = Time.time + 0.06f;
        return true;
    }

    private static Vector3 Hit(Ray aim, float range, int damage)
    {
        if (!Physics.Raycast(aim, out RaycastHit hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return aim.GetPoint(range);
        }

        hit.collider.GetComponentInParent<WaveOneZombie>()?.TakeDamage(damage);
        hit.collider.GetComponentInParent<Widowmayer>()?.TakeDamage(damage);
        return hit.point;
    }
}
