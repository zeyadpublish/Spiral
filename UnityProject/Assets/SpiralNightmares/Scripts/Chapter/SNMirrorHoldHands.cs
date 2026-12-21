// Spiral Nightmares - GB-15: during the mirror exit the two children hold hands.
// Runs after the Animator has posed the skeleton: the inner arms are turned with two-bone IK so the
// inner hands meet between the children (Mixamo walk keeps playing on the rest of the body).
using UnityEngine;

namespace SpiralNightmares
{
    public class SNMirrorHoldHands : MonoBehaviour
    {
        public Transform partner;
        public bool isLeftOfPartner;   // this child stands on the -x side, so it uses its right arm
        public float weight;
        Animator anim;

        void Awake() { anim = GetComponent<Animator>(); if (!anim) anim = GetComponentInChildren<Animator>(); }

        void LateUpdate()
        {
            if (weight <= 0.001f || !partner || !anim || !anim.isHuman) return;
            bool right = isLeftOfPartner;
            var up = anim.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            var lo = anim.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            var ha = anim.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            if (!up || !lo || !ha || !hips) return;
            // GB-15p2: both children aim their inner hand at ONE shared point between their bodies,
            // so the hands meet instead of chasing each other's moving hand.
            Vector3 mid = Vector3.Lerp(transform.position, partner.position, 0.5f);
            float hy = hips.position.y + 0.02f * transform.lossyScale.y;
            Vector3 fwd = (transform.forward + partner.forward).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = transform.forward;
            Vector3 target = new Vector3(mid.x, hy, mid.z) - fwd * 0.22f * transform.lossyScale.y;   // GB-15q2: clasp behind the bodies, toward the camera, so it is visible
            float w = Mathf.Clamp01(weight);
            target = Vector3.Lerp(ha.position, target, w);
            Vector3 side = (partner.position - transform.position).normalized;
            Vector3 hint = up.position + side * 0.3f + Vector3.down * 0.4f - fwd * 0.4f;
            var panim = partner.GetComponent<Animator>(); if (!panim) panim = partner.GetComponentInChildren<Animator>();
            Transform ph = panim && panim.isHuman ? panim.GetBoneTransform(right ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand) : null;
            for (int it = 0; it < 3; it++) Solve(up, lo, ha, target, hint);
            if (Time.frameCount % 15 == 0) Debug.Log($"GB15P2 hands {name} w={weight:F2} hand={ha.position:F2} target={target:F2} err={Vector3.Distance(ha.position, target):F3} partnerHand={(ph ? ph.position.ToString("F2") : "-")} dist={(ph ? Vector3.Distance(ha.position, ph.position) : -1f):F2}");
        }

        static void Solve(Transform up, Transform lo, Transform ha, Vector3 target, Vector3 hint)
        {
            float a = Vector3.Distance(up.position, lo.position);
            float b = Vector3.Distance(lo.position, ha.position);
            Vector3 toT = target - up.position;
            float d = Mathf.Clamp(toT.magnitude, 0.02f, (a + b) * 0.98f);
            Vector3 dir = toT.normalized;
            // elbow position by law of cosines, bent toward the hint
            float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            float angA = Mathf.Acos(cosA);
            Vector3 pole = hint - up.position;
            Vector3 bend = Vector3.ProjectOnPlane(pole, dir).normalized;
            if (bend.sqrMagnitude < 0.001f) bend = Vector3.ProjectOnPlane(Vector3.down, dir).normalized;
            Vector3 elbow = up.position + (dir * Mathf.Cos(angA) + bend * Mathf.Sin(angA)) * a;
            up.rotation = Quaternion.FromToRotation(lo.position - up.position, elbow - up.position) * up.rotation;
            lo.rotation = Quaternion.FromToRotation(ha.position - lo.position, target - lo.position) * lo.rotation;
        }
    }
}
