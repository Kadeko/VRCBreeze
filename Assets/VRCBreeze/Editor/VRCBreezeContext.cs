using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using static UnityEngine.Object;
using UnityRandom = UnityEngine.Random;

namespace VRCBreeze
{
    [DependsOnContext(typeof(AnimatorServicesContext))]
    public sealed class VRCBreezeContext : IExtensionContext
    {
        BuildContext context;
        AnimatorServicesContext asc;
        VirtualControllerContext vcc;
        VirtualAnimatorController fx;
        readonly Dictionary<(VRCBreezeCreator, Direction), VirtualClip> generatedClips = new();
        bool writeDefaults;

        public void OnActivate(BuildContext context)
        {
            this.context = context;
            asc = context.Extension<AnimatorServicesContext>();
            vcc = context.Extension<VirtualControllerContext>();
            fx = asc.ControllerContext.Controllers[VRCAvatarDescriptor.AnimLayerType.FX];
            writeDefaults = CalculateWriteDefaults();
        }

        public void OnDeactivate(BuildContext context)
        {
            if (context != this.context) return;
            asc = null;
            vcc = null;
            fx = null;
            generatedClips.Clear();
            this.context = null;
        }

        public void Install(VRCBreezeCreator creator)
        {
            if (creator == null) return;
            if (creator.windPattern == null || creator.windPattern.length == 0) return;
            if (creator.bones == null || creator.bones.Length == 0) return;

            // Set constraints
            SetConstraints(creator);

            // Setup Physbones
            SetupPhysbones(creator);

            // Clear custom animations, if unused.
            if (!creator.useCustomAnimations)
                ClearCustomAnimations(creator);

            // Create / Handle animations
            if (creator.breezeForward == null)
                CreateBreezeAnimation(creator, Direction.Forward);
            else
                HandleCustomAnimation(creator, Direction.Forward, creator.breezeForward);

            if (creator.breezeBackward == null)
                CreateBreezeAnimation(creator, Direction.Backward);
            else
                HandleCustomAnimation(creator, Direction.Backward, creator.breezeBackward);

            if (creator.breezeLeft == null)
                CreateBreezeAnimation(creator, Direction.Left);
            else
                HandleCustomAnimation(creator, Direction.Left, creator.breezeLeft);

            if (creator.breezeRight == null)
                CreateBreezeAnimation(creator, Direction.Right);
            else
                HandleCustomAnimation(creator, Direction.Right, creator.breezeRight);

            // Assign animations to controller
            AssignAnimationsToController(creator);

            // Remove creator component
            DestroyImmediate(creator);
        }

        #region Setup Components
        private void SetConstraints(VRCBreezeCreator creator)
        {
            if (creator.rotationConstraint == null || creator.windAnchor == null)
                return;

            creator.rotationConstraint.Sources.Clear();

            creator.rotationConstraint.Sources.Add(new()
            {
                SourceTransform = creator.windAnchor.transform,
                Weight = 1f
            });

            creator.rotationConstraint.ActivateConstraint();
        }

        private void SetupPhysbones(VRCBreezeCreator creator)
        {
            var allPhysBones = context.AvatarRootObject.GetComponentsInChildren<VRCPhysBone>(true);
            if (allPhysBones.Length == 0) return;
            foreach (var boneObject in creator.bones)
            {
                if (boneObject.breezeBone == null) continue;
                var boneTransform = boneObject.breezeBone.transform;
                foreach (var pb in allPhysBones)
                {
                    var transform = pb.GetRootTransform();
                    if (transform == boneTransform || boneTransform.IsChildOf(transform))
                    {
                        bool isIgnored = false;
                        foreach (var ignoreTransform in pb.ignoreTransforms)
                        {
                            if (ignoreTransform == null) continue;
                            if (ignoreTransform == boneTransform || boneTransform.IsChildOf(ignoreTransform))
                            {
                                isIgnored = true;
                                break;
                            }
                        }
                        if (!isIgnored) pb.isAnimated = true;
                    }
                }
            }
        }
        #endregion

        #region Create/Handle Animations
        private void CreateBreezeAnimation(VRCBreezeCreator creator, Direction direction)
        {
            var clip = VirtualClip.Create("N/A");
            clip.Settings = new AnimationClipSettings { loopTime = true, };
            var tangentMode = SetTangentMode(creator.tangentMode);

            var allPhysBones = context.AvatarRootObject.GetComponentsInChildren<VRCPhysBone>(true);

            foreach (var boneObject in creator.bones)
            {
                if (boneObject.breezeBone == null || boneObject.breezeBoneWeight == 0f) continue;

                var curveX = new AnimationCurve();
                var curveY = new AnimationCurve();
                var curveZ = new AnimationCurve();
                var curveW = new AnimationCurve();

                var boneTransform = boneObject.breezeBone.transform;
                var path = asc.ObjectPathRemapper.GetVirtualPathForObject(boneTransform);

                var axis = Vector3.zero;
                switch (direction)
                {
                    case Direction.Forward:
                        axis = boneObject.invertZ ? Vector3.forward : Vector3.back;
                        break;
                    case Direction.Backward:
                        axis = boneObject.invertZ ? Vector3.back : Vector3.forward;
                        break;
                    case Direction.Left:
                        axis = boneObject.invertX ? Vector3.right : Vector3.left;
                        break;
                    case Direction.Right:
                        axis = boneObject.invertX ? Vector3.left : Vector3.right;
                        break;
                }

                var worldStartRot = boneTransform.rotation;
                var localStartRot = worldStartRot;

                var physBone = boneObject.usePhysBoneLimits ? FindControllingPhysBone(allPhysBones, boneTransform) : null;
                var hasLimit = physBone != null && physBone.limitType != VRCPhysBoneBase.LimitType.None;
                var restDirection = hasLimit ? GetBoneRestDirection(boneTransform) : Vector3.up;

                var keyFrames = creator.windPattern.keys;
                for (int keyFrame = 0; keyFrame < keyFrames.Length; keyFrame++)
                {
                    var curveStrength = 0f;
                    if (keyFrame < keyFrames.Length - 1)
                    {
                        curveStrength = Mathf.Clamp(keyFrames[keyFrame].value, 0f, 1f);
                    }
                    else
                    {
                        curveStrength = Mathf.Clamp(keyFrames[0].value, 0f, 1f);
                    }

                    var angle = Mathf.Abs(creator.windSpeed * boneObject.breezeBoneWeight * curveStrength);

                    var rotationAxis = Vector3.Cross(Vector3.up, axis).normalized;
                    if (Mathf.Approximately(rotationAxis.sqrMagnitude, 0f))
                    {
                        rotationAxis = Vector3.forward;
                    }

                    var bend = Quaternion.AngleAxis(angle, rotationAxis);
                    if (hasLimit)
                        bend = ApplyPhysBoneLimit(physBone, bend, restDirection, worldStartRot);

                    var worldMiddleRot = bend * worldStartRot;
                    var localMiddleRot = worldMiddleRot;
                    var parent = boneTransform.parent;
                    if (parent != null)
                    {
                        var invertParentRotation = Quaternion.Inverse(parent.rotation);
                        localStartRot = invertParentRotation * localStartRot;
                        localMiddleRot = invertParentRotation * localMiddleRot;
                    }

                    var time = creator.moveBonesAtRandomTime ? Mathf.Clamp(keyFrames[keyFrame].time + UnityRandom.Range(-(creator.randomRange), creator.randomRange), 0f, keyFrames[keyFrames.Length - 1].time) : keyFrames[keyFrame].time;

                    curveX.AddKey(time, localMiddleRot.x);
                    curveY.AddKey(time, localMiddleRot.y);
                    curveZ.AddKey(time, localMiddleRot.z);
                    curveW.AddKey(time, localMiddleRot.w);
                }
                clip.SetFloatCurve(path, typeof(Transform), "localRotation.x", curveX);
                clip.SetFloatCurve(path, typeof(Transform), "localRotation.y", curveY);
                clip.SetFloatCurve(path, typeof(Transform), "localRotation.z", curveZ);
                clip.SetFloatCurve(path, typeof(Transform), "localRotation.w", curveW);

                AnimationUtility.SetKeyLeftTangentMode(curveX, 0, tangentMode);
                AnimationUtility.SetKeyRightTangentMode(curveX, curveX.length - 1, tangentMode);
                AnimationUtility.SetKeyLeftTangentMode(curveY, 0, tangentMode);
                AnimationUtility.SetKeyRightTangentMode(curveY, curveY.length - 1, tangentMode);
                AnimationUtility.SetKeyLeftTangentMode(curveZ, 0, tangentMode);
                AnimationUtility.SetKeyRightTangentMode(curveZ, curveZ.length - 1, tangentMode);
                AnimationUtility.SetKeyLeftTangentMode(curveW, 0, tangentMode);
                AnimationUtility.SetKeyRightTangentMode(curveW, curveW.length - 1, tangentMode);
            }

            switch (direction)
            {
                case Direction.Left:
                    clip.Name = "VRCBreeze_+X";
                    break;
                case Direction.Right:
                    clip.Name = "VRCBreeze_-X";
                    break;
                case Direction.Forward:
                    clip.Name = "VRCBreeze_+Z";
                    break;
                case Direction.Backward:
                    clip.Name = "VRCBreeze_-Z";
                    break;
            }

            generatedClips[(creator, direction)] = clip;
        }

        private void HandleCustomAnimation(VRCBreezeCreator creator, Direction direction, AnimationClip clip)
        {
            var virtualClip = vcc.Clone(clip);
            var settings = virtualClip.Settings;
            settings.loopTime = true;
            virtualClip.Settings = settings;
            generatedClips[(creator, direction)] = virtualClip;
        }

        private void ClearCustomAnimations(VRCBreezeCreator creator)
        {
            creator.breezeForward = null;
            creator.breezeBackward = null;
            creator.breezeLeft = null;
            creator.breezeRight = null;
        }

        private static AnimationUtility.TangentMode SetTangentMode(TangentMode mode)
        {
            switch (mode)
            {
                case TangentMode.Linear:
                    return AnimationUtility.TangentMode.Linear;
                default:
                    return AnimationUtility.TangentMode.Auto;
            }
        }
        #endregion

        #region Physbone Limits
        private static readonly Vector3 HingeAxis = Vector3.right;

        private static VRCPhysBone FindControllingPhysBone(VRCPhysBone[] allPhysBones, Transform bone)
        {
            VRCPhysBone best = null;
            int bestDistance = int.MaxValue;

            foreach (var pb in allPhysBones)
            {
                var root = pb.GetRootTransform();
                if (root == null) continue;

                int distance = 0;
                var t = bone;
                while (t != null && t != root)
                {
                    t = t.parent;
                    distance++;
                }
                if (t == null) continue;

                bool isIgnored = false;
                foreach (var ignore in pb.ignoreTransforms)
                {
                    if (ignore == null) continue;
                    if (ignore == bone || bone.IsChildOf(ignore))
                    {
                        isIgnored = true;
                        break;
                    }
                }
                if (isIgnored) continue;

                if (distance < bestDistance)
                {
                    best = pb;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private static Vector3 GetBoneRestDirection(Transform bone)
        {
            foreach (Transform child in bone)
            {
                var d = child.position - bone.position;
                if (d.sqrMagnitude > 1e-8f) return d.normalized;
            }
            if (bone.parent != null)
            {
                var d = bone.position - bone.parent.position;
                if (d.sqrMagnitude > 1e-8f) return d.normalized;
            }
            return bone.up;
        }

        private static Quaternion ApplyPhysBoneLimit(VRCPhysBone pb, Quaternion bend, Vector3 restDirection, Quaternion boneRotation)
        {
            var localDir = Quaternion.Inverse(boneRotation) * restDirection;
            var limitSpace = boneRotation * Quaternion.FromToRotation(Vector3.up, localDir) * Quaternion.Euler(pb.limitRotation);
            var invLimitSpace = Quaternion.Inverse(limitSpace);

            var restLocal = invLimitSpace * restDirection;
            var targetLocal = invLimitSpace * (bend * restDirection);

            var clampedRest = ClampDirectionToLimit(pb, restLocal);
            var clampedTarget = ClampDirectionToLimit(pb, targetLocal);

            var localDelta = Quaternion.FromToRotation(clampedRest, clampedTarget);
            return limitSpace * localDelta * invLimitSpace;
        }

        private static Vector3 ClampDirectionToLimit(VRCPhysBone pb, Vector3 direction)
        {
            direction.Normalize();

            switch (pb.limitType)
            {
                case VRCPhysBoneBase.LimitType.Angle:
                    {
                        float max = Mathf.Max(pb.maxAngleX, 0f) * Mathf.Deg2Rad;
                        return Vector3.RotateTowards(Vector3.up, direction, max, 0f);
                    }
                case VRCPhysBoneBase.LimitType.Hinge:
                    {
                        float max = Mathf.Max(pb.maxAngleX, 0f) * Mathf.Deg2Rad;
                        var planar = Vector3.ProjectOnPlane(direction, HingeAxis);
                        if (planar.sqrMagnitude < 1e-8f) return Vector3.up;
                        return Vector3.RotateTowards(Vector3.up, planar.normalized, max, 0f);
                    }
                case VRCPhysBoneBase.LimitType.Polar:
                    {
                        var euler = Quaternion.FromToRotation(Vector3.up, direction).eulerAngles;
                        float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), -pb.maxAngleX, pb.maxAngleX);
                        float yaw = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.z), -pb.maxAngleZ, pb.maxAngleZ);
                        return Quaternion.Euler(pitch, 0f, yaw) * Vector3.up;
                    }
                default:
                    return direction;
            }
        }
        #endregion

        #region Animator Controller
        private void AssignAnimationsToController(VRCBreezeCreator creator)
        {
            if (!asc.ControllerContext.Controllers.TryGetValue(creator, out var sourceAnimatorController))
                return;

            // Breeze Layer
            VirtualLayer fxLayer = null;
            foreach (var layer in sourceAnimatorController.Layers)
            {
                if (string.Equals(layer.Name, "breeze", StringComparison.OrdinalIgnoreCase))
                {
                    fxLayer = layer;
                    break;
                }
            }
            if (fxLayer == null)
                return;

            // Breeze Blend Tree
            VirtualState breezeState = null;
            foreach (var state in fxLayer.StateMachine.AllStates())
            {
                if (string.Equals(state.Name, "breeze blend tree", StringComparison.OrdinalIgnoreCase))
                {
                    breezeState = state;
                    break;
                }
            }
            if (breezeState == null)
                return;

            var blendTree = breezeState.Motion as VirtualBlendTree;
            if (blendTree == null)
                return;

            // Breeze Tree
            VirtualBlendTree breezeTree = null;
            foreach (var child in blendTree.Children)
            {
                if (child.Motion is VirtualBlendTree bt && string.Equals(bt.Name, "breeze tree", StringComparison.OrdinalIgnoreCase))
                {
                    breezeTree = bt;
                    break;
                }
            }
            if (breezeTree == null)
                return;

            // Breeze World
            VirtualBlendTree breezeWorld = null;
            foreach (var child in breezeTree.Children)
            {
                if (child.Motion is VirtualBlendTree bt && string.Equals(bt.Name, "world", StringComparison.OrdinalIgnoreCase))
                {
                    breezeWorld = bt;
                    break;
                }
            }
            if (breezeWorld == null)
                return;

            var worldChildren = breezeWorld.Children;
            if (worldChildren.Count < 4)
                return;

            worldChildren[(int)Direction.Left].Motion = generatedClips[(creator, Direction.Left)];
            worldChildren[(int)Direction.Right].Motion = generatedClips[(creator, Direction.Right)];
            worldChildren[(int)Direction.Forward].Motion = generatedClips[(creator, Direction.Forward)];
            worldChildren[(int)Direction.Backward].Motion = generatedClips[(creator, Direction.Backward)];

            breezeWorld.Children = worldChildren;

            // Breeze Local
            VirtualBlendTree breezeLocal = null;
            foreach (var child in breezeTree.Children)
            {
                if (child.Motion is VirtualBlendTree bt && string.Equals(bt.Name, "local", StringComparison.OrdinalIgnoreCase))
                {
                    breezeLocal = bt;
                    break;
                }
            }
            if (breezeLocal == null)
                return;

            var localChildren = breezeLocal.Children;
            if (localChildren.Count < 5)
                return;

            localChildren[0].Motion = generatedClips[(creator, Direction.Forward)];
            localChildren[1].Motion = generatedClips[(creator, Direction.Left)];
            localChildren[2].Motion = generatedClips[(creator, Direction.Backward)];
            localChildren[3].Motion = generatedClips[(creator, Direction.Right)];
            localChildren[4].Motion = generatedClips[(creator, Direction.Forward)];

            breezeLocal.Children = localChildren;

            // Install the modified controller to main FX layer
            fx.Parameters = fx.Parameters.SetItems(sourceAnimatorController.Parameters);
            foreach (var layer in sourceAnimatorController.Layers)
            {
                if (creator.enableAutomaticWriteDefaults)
                {
                    foreach (var state in layer.StateMachine.AllStates())
                        state.WriteDefaultValues = writeDefaults;
                }
                fx.AddLayer(LayerPriority.Default, layer);
            }
        }

        public bool CalculateWriteDefaults()
        {
            int wdOffCount = 0, wdOnCount = 0;
            foreach (var layer in fx.Layers)
            {
                if (layer.BlendingMode == AnimatorLayerBlendingMode.Additive)
                    continue;

                var stateMachine = layer.StateMachine;

                if (stateMachine.StateMachines.Count == 0 &&
                    stateMachine.States.Count == 1 &&
                    stateMachine.AnyStateTransitions.Count == 0)
                {
                    var defaultState = stateMachine.DefaultState;
                    if (defaultState != null &&
                        defaultState.Transitions.Count == 0 &&
                        defaultState.Motion is VirtualBlendTree)
                        continue;
                }
                foreach (var state in stateMachine.AllStates())
                    if (state.WriteDefaultValues)
                        wdOnCount++;
                    else
                        wdOffCount++;
            }
            return wdOnCount > wdOffCount;
        }
#endregion
    }
}