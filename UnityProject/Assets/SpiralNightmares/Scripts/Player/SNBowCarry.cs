// Spiral Nightmares - the archer's downloaded bow (itch.io KayKit bow) rides on his back by default,
// like Little Nightmares. The action button (keyboard Q, gamepad right shoulder / R1, or right trigger / R2) takes it into the hand or puts it back.
// While pushing or pulling, the bow always stays on the back: pushing is done with open palms.
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpiralNightmares
{
    public class SNBowCarry : MonoBehaviour
    {
        public Transform bow;
        public bool Drawn => drawn;
        public bool OnBack => bow && back && bow.parent == back;

        Transform back, hand;
        Transform handParent;
        Vector3 handLocalPos; Quaternion handLocalRot; Vector3 handLocalScale = Vector3.one * 0.6f;
        bool drawn;
        SNPlayerMotor motor;
        SNInteractor inter;
        Animator anim;

        // back placement, in the back bone's local space, solved at start from the character orientation
        void Start()
        {
            motor = GetComponent<SNPlayerMotor>();
            inter = GetComponent<SNInteractor>();
            anim = GetComponentInChildren<Animator>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Held_Bow") { bow = t; break; }
            if (!bow || anim == null || !anim.isHuman) { enabled = false; return; }
            bowSmr = bow.GetComponentInChildren<SkinnedMeshRenderer>();
            handParent = bow.parent;
            handLocalPos = bow.localPosition; handLocalRot = bow.localRotation; handLocalScale = bow.localScale;
            var chest = anim.GetBoneTransform(HumanBodyBones.UpperChest);
            if (!chest) chest = anim.GetBoneTransform(HumanBodyBones.Chest);
            if (!chest) chest = anim.GetBoneTransform(HumanBodyBones.Spine);
            hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            back = new GameObject("BowBackSocket").transform;
            back.SetParent(chest, false);
            Stow();
        }

        SkinnedMeshRenderer bowSmr;
        Transform chestBone;

        void Stow()
        {
            drawn = false;
            PlaceOnBack();
        }

        bool bowLit;
        // GB-14: the stowed bow is diagonal on the back, but in the dark scene its wood reads almost black against the
        // wall and floor. Lift it with a soft emission of its own downloaded texture so the bow shape reads.
        void BowReadable()
        {
            if (bowLit) return;
            bowLit = true;
            foreach (var r in bow.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.materials)
                {
                    m.EnableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(0.85f, 0.62f, 0.38f));
                    var bt = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                    if (bt && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", bt);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
        }

        void PlaceOnBack()
        {
            bow.SetParent(back, false);
            // GB-7: sling the bow diagonally across the back, flat against the torso (like Little Nightmares).
            // Use the bow mesh's own axes: longest axis = bow length, thinnest axis = bow plane normal.
            bow.localRotation = Quaternion.identity;
            bow.localPosition = Vector3.zero;
            // GB-6: make the slung bow read clearly from the gameplay camera: a bit larger than the held scale.
            bow.localScale = handParent ? Vector3.Scale(handLocalScale, new Vector3(1.3f, 1.3f, 1.3f)) : bow.localScale;   // GB-14v: 1.6 made the bow taller than the archer
            var smr = bowSmr;
            Mesh mesh = smr ? smr.sharedMesh : null;
            Vector3 lenAxis = Vector3.right, thinAxis = Vector3.up;
            if (mesh)
            {
                var sz = mesh.bounds.size;
                int li = sz.x >= sz.y && sz.x >= sz.z ? 0 : (sz.y >= sz.z ? 1 : 2);
                int ti = sz.x <= sz.y && sz.x <= sz.z ? 0 : (sz.y <= sz.z ? 1 : 2);
                lenAxis = li == 0 ? Vector3.right : li == 1 ? Vector3.up : Vector3.forward;
                thinAxis = ti == 0 ? Vector3.right : ti == 1 ? Vector3.up : Vector3.forward;
            }
            Transform mt = smr ? smr.transform : bow;
            Vector3 up = transform.up, fwd = transform.forward, right = transform.right;
            // GB-13: the gameplay camera looks at the archer's side. A bow lying flat on the back (plane normal
            // pointing out of the back) is edge-on from the side and reads as a thin line. Turn the bow so its
            // flat face points to the camera side, and slant its length from the upper back down toward the rear hip,
            // so the curved limbs and string read as a diagonal bow behind the torso.
            Vector3 diag = (up * 1.0f - fwd * 0.8f).normalized;
            Vector3 backDir = -fwd;
            Quaternion target = Quaternion.LookRotation(right, diag);
            Quaternion current = Quaternion.LookRotation(mt.TransformDirection(thinAxis), mt.TransformDirection(lenAxis));
            bow.rotation = target * Quaternion.Inverse(current) * bow.rotation;
            // centre the bow on the back, just behind the torso surface
            Bounds bb = BakedBounds(smr);
            Bounds cb = BodyBounds();
            float backSurface = Vector3.Dot(cb.center, backDir) + ProjectExtent(cb, backDir);
            Vector3 want = cb.center;
            want += backDir * (backSurface - Vector3.Dot(cb.center, backDir) + 0.16f);   // GB-13: clear of the torso so it shows behind the silhouette
            want += up * 0.02f;
            // keep the lateral centre on the spine
            want -= right * Vector3.Dot(want - cb.center, right);
            // GB-14v: the body bounds include the arms and held props, so their back surface sat far behind the torso and
            // the bow floated in the air behind him. Anchor on the spine bone instead: put the bow's nearest point
            // (toward the body) just behind the spine, offset by the torso half-depth.
            var spine = anim ? anim.GetBoneTransform(HumanBodyBones.Chest) : null;
            if (!spine && anim) spine = anim.GetBoneTransform(HumanBodyBones.Spine);
            if (spine)
            {
                // GB-14v: use the real bow vertices, not the axis-aligned box corners (a diagonal bow's box reaches much
                // closer to the body than the bow itself does).
                float nearBack = float.MaxValue;
                if (smr && smr.sharedMesh && smr.sharedMesh.isReadable)
                {
                    var bm = new Mesh(); smr.BakeMesh(bm, true);
                    foreach (var v in bm.vertices) nearBack = Mathf.Min(nearBack, Vector3.Dot(smr.transform.TransformPoint(v), backDir));
                }
                if (nearBack == float.MaxValue) nearBack = Vector3.Dot(bb.center, backDir);
                float torsoHalf = 0.15f * Mathf.Max(0.01f, transform.lossyScale.y);
                float shift = Vector3.Dot(spine.position, backDir) + torsoHalf + 0.03f - nearBack;
                want = bb.center + backDir * shift;
            }
            bow.position += want - bb.center;
            if (Time.frameCount % 30 == 0) Debug.Log($"GB14VPLACE f={Time.frameCount} cb.c={cb.center:F2} cb.s={cb.size:F2} bb.c={bb.center:F2} bb.s={bb.size:F2} want={want:F2} backDir={backDir:F2} fwd={fwd:F2} root={transform.position:F2} bowPos={bow.position:F2} smr={(smr ? smr.name : "null")} meshBounds={(mesh ? mesh.bounds.ToString("F2") : "-")}");
        }

        Bounds BakedBounds(SkinnedMeshRenderer smr)
        {
            if (!smr) return BoundsOf(bow);
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var vs = baked.vertices;
            if (vs.Length == 0) return smr.bounds;
            var b = new Bounds(smr.transform.TransformPoint(vs[0]), Vector3.zero);
            foreach (var v in vs) b.Encapsulate(smr.transform.TransformPoint(v));
            return b;
        }

        Bounds BodyBounds()
        {
            Bounds b = new Bounds(transform.position + Vector3.up, Vector3.one * 0.3f);
            bool first = true;
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.transform == bow || smr.transform.IsChildOf(bow)) continue;
                var bb = BakedBounds(smr);
                if (first) { b = bb; first = false; } else b.Encapsulate(bb);
            }
            return b;
        }

        static float ProjectExtent(Bounds b, Vector3 dir)
        {
            Vector3 e = b.extents;
            return Mathf.Abs(dir.x) * e.x + Mathf.Abs(dir.y) * e.y + Mathf.Abs(dir.z) * e.z;
        }

        void Draw()
        {
            drawn = true;
            bow.SetParent(handParent, false);
            bow.localPosition = handLocalPos; bow.localRotation = handLocalRot; bow.localScale = handLocalScale;
        }

        static Bounds BoundsOf(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
        static Vector3 LongestAxisWorld(Transform t)
        {
            var mf = t.GetComponentInChildren<MeshFilter>();
            if (mf && mf.sharedMesh)
            {
                var s = mf.sharedMesh.bounds.size;
                Vector3 axis = s.x >= s.y && s.x >= s.z ? Vector3.right : (s.y >= s.z ? Vector3.up : Vector3.forward);
                return mf.transform.TransformDirection(axis).normalized;
            }
            // no mesh filter (e.g. skinned): use the renderer bounds diagonal in the bow root's local space
            var rs = t.GetComponentsInChildren<Renderer>();
            Bounds lb = new Bounds();
            bool first = true;
            foreach (var r in rs)
            {
                var b = r.bounds;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 p = b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    p = t.InverseTransformPoint(p);
                    if (first) { lb = new Bounds(p, Vector3.zero); first = false; } else lb.Encapsulate(p);
                }
            }
            var sz = lb.size;
            Vector3 la = sz.x >= sz.y && sz.x >= sz.z ? Vector3.right : (sz.y >= sz.z ? Vector3.up : Vector3.forward);
            return t.TransformDirection(la).normalized;
        }

        bool ActionPressed()
        {
            if (motor && motor.useExternalInput) return false;
            var kb = Keyboard.current;
            if (kb != null && motor && motor.localPlayerIndex == 0 && kb.qKey.wasPressedThisFrame) return true;
            var pad = motor ? motor.AssignedGamepad : null;
            if (pad != null && pad.rightShoulder.wasPressedThisFrame) return true;
            if (pad != null && pad.rightTrigger.wasPressedThisFrame) return true; // R2 takes the bow from the back / puts it back
            return false;
        }

        void LateUpdate()
        {
            if (!bow || !back) return;
            bool gripping = motor && (motor.Grip == SNGrip.Push || motor.Grip == SNGrip.Pull);
            if (gripping && drawn) { Stow(); return; }
            if (ActionPressed() && !gripping)
            {
                if (drawn) Stow(); else Draw();
            }
            // GB-14: the socket hangs from the chest bone, which bends and twists in the pull/push clips and swung the
            // stowed bow round in front of the children as a pale streak. Re-solve the stowed pose every frame from the body.
            if (!drawn && bow.parent == back) { PlaceOnBack(); BowReadable(); }
            // keep the stowed bow oriented with the body (socket follows the bone)
        }
    }
}
