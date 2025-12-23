using Anaglyph.Netcode;
using Anaglyph.XRTemplate;
using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace Anaglyph.Lasertag
{
	public class Bullet : NetworkBehaviour
	{

        [Tooltip("闪烁持续时间（秒）")]
		public float flashDuration = 0.15f;

		//[Tooltip("闪烁时的颜色")]
		//public Color flashColor = Color.red; // 默认红色闪烁

		private const float MaxTravelDist = 50;

		[SerializeField] private float metersPerSecond;
		[SerializeField] private AnimationCurve damageOverDistance = AnimationCurve.Constant(0, MaxTravelDist, 50f);

		[SerializeField] private int despawnDelay = 1;

		[SerializeField] private AudioClip fireSFX;
		[SerializeField] private AudioClip collideSFX;

		private NetworkVariable<NetworkPose> spawnPoseSync = new();
		public Pose SpawnPose => spawnPoseSync.Value;

		private Ray fireRay;
		private bool isAlive;
		private float spawnedTime;
		private float envHitDist;
		private float travelDist;

		public event Action OnFire = delegate { };
		public event Action OnCollide = delegate { };

		private void Awake()
		{
			spawnPoseSync.OnValueChanged += OnSpawnPosChange;
		}

		public override void OnNetworkSpawn()
		{
			envHitDist = MaxTravelDist;
			isAlive = true;
			spawnedTime = Time.time;

			if (IsOwner)
			{
				spawnPoseSync.Value = new NetworkPose(transform);
			}
			else
			{
				SetPose(SpawnPose);
			}

			OnFire.Invoke();
			AudioSource.PlayClipAtPoint(fireSFX, transform.position);

			fireRay = new(transform.position, transform.forward);
			if (EnvironmentMapper.Raycast(fireRay, MaxTravelDist, out var envCast))
				if (IsOwner)
					envHitDist = envCast.distance;
				else
					EnvironmentRaycastRpc(envCast.distance);
		}

		[Rpc(SendTo.Owner)]
		private void EnvironmentRaycastRpc(float dist)
		{
			if (dist > EnvironmentMapper.Instance.MaxEyeDist)
				envHitDist = Mathf.Min(envHitDist, dist);
		}

		private void OnSpawnPosChange(NetworkPose p, NetworkPose v) => SetPose(v);

		private void SetPose(Pose pose)
		{
			transform.SetPositionAndRotation(pose.position, pose.rotation);
		}

		private void Update()
		{
			if (isAlive)
			{
				float lifeTime = Time.time - spawnedTime;
				Vector3 prevPos = transform.position;
				travelDist = metersPerSecond * lifeTime;

				transform.position = fireRay.GetPoint(travelDist);

				if (IsOwner)
				{
					bool didHitEnv = travelDist > envHitDist;

					if (didHitEnv)
						transform.position = fireRay.GetPoint(envHitDist);

					bool didHitPhys = Physics.Linecast(prevPos, transform.position, out var physHit,
						Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

					if (didHitPhys)
					{
						HitRpc(physHit.point, physHit.normal);

						var col = physHit.collider;

						if (col.CompareTag(Networking.Avatar.Tag))
						{
							var av = col.GetComponentInParent<Networking.Avatar>();
							float damage = damageOverDistance.Evaluate(travelDist);
                            Debug.Log($"HitName :{col.name}");
							if (col.name == "Body")
                            {
                                damage = damage * 0.4f;
								GameObject chestMesh = av.gameObject.transform.Find("Chest/Body/ShowChestHit").gameObject;
								GameObject bodyMesh = av.gameObject.transform.Find("Chest/Body/ShowBodyHit").gameObject;
								Flash(chestMesh);
								Flash(bodyMesh);
							}
							if (col.name == "Helmet")
							{
								GameObject helmetMesh = av.gameObject.transform.Find("Headset/ShowHelmetHit").gameObject;
								Flash(helmetMesh);
							}
							av.DamageRpc(damage, OwnerClientId);
						}

					}
					else if (didHitEnv)
					{
						Vector3 envHitPoint = fireRay.GetPoint(envHitDist);
						HitRpc(envHitPoint, -transform.forward);
					}
				}
			}
		}

		// 触发闪烁效果
		public void Flash(GameObject go)
		{
			if (go == null) return;

            // 停止可能的旧协程，开始新的闪烁
            StopCoroutine(FlashCoroutine(go));
			StartCoroutine(FlashCoroutine(go));
		}

		// 闪烁协程：增强发光 -> 等待 -> 恢复
		private IEnumerator FlashCoroutine(GameObject go)
		{
			// 1. 瞬间增强自发光（闪一下）
			go.SetActive(true);
            // 2. 保持闪烁状态
            yield return new WaitForSeconds(flashDuration);
            // 3. 恢复原始状态
            go.SetActive(false);
        }

		[Rpc(SendTo.Everyone)]
		private void HitRpc(Vector3 pos, Vector3 norm)
		{
			transform.position = pos;
			transform.up = norm;
			isAlive = false;

			OnCollide.Invoke();
			AudioSource.PlayClipAtPoint(collideSFX, transform.position);

			if (IsOwner)
			{
				StartCoroutine(D());
				IEnumerator D() {
					yield return new WaitForSeconds(despawnDelay);
					NetworkObject.Despawn();
				}
			}
		}
	}
}