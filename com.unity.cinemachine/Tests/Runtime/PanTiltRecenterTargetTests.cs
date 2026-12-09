using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;

namespace Unity.Cinemachine.Tests
{
    [TestFixture]
    public class PanTiltRecenterTargetTests : CinemachineRuntimeTimeInvariantFixtureBase
    {
        static readonly Quaternion k_TargetRotation = Quaternion.Euler(20, 60, 0);
        static readonly Quaternion k_ParentRotation = Quaternion.Euler(10, -45, 15);
        static readonly Quaternion k_LookAtRotation = Quaternion.Euler(-15, -30, 0);
        static readonly Quaternion k_WorldUpRotation = Quaternion.Euler(0, 0, 30);

        static IEnumerable RecenterCases
        {
            get
            {
                yield return new TestCaseData(CinemachinePanTilt.ReferenceFrames.ParentObject,
                    CinemachinePanTilt.RecenterTargetModes.TrackingTargetForward, false, false, false).SetName("ParentObject_NoParent").Returns(null);
                yield return new TestCaseData(CinemachinePanTilt.ReferenceFrames.ParentObject,
                    CinemachinePanTilt.RecenterTargetModes.TrackingTargetForward, true, false, false).SetName("ParentObject_RotatedParent").Returns(null);
                yield return new TestCaseData(CinemachinePanTilt.ReferenceFrames.World,
                    CinemachinePanTilt.RecenterTargetModes.TrackingTargetForward, true, false, false).SetName("World_RotatedParent").Returns(null);
                yield return new TestCaseData(CinemachinePanTilt.ReferenceFrames.TrackingTarget,
                    CinemachinePanTilt.RecenterTargetModes.TrackingTargetForward, false, false, false).SetName("TrackingTarget").Returns(null);
                yield return new TestCaseData(CinemachinePanTilt.ReferenceFrames.LookAtTarget,
                    CinemachinePanTilt.RecenterTargetModes.LookAtTargetForward, true, false, false).SetName("LookAtTarget_RotatedParent").Returns(null);
                yield return new TestCaseData(CinemachinePanTilt.ReferenceFrames.TrackingTarget,
                    CinemachinePanTilt.RecenterTargetModes.LookAtTargetForward, false, true, false).SetName("TrackingTarget_SeparateLookAt").Returns(null);
                yield return new TestCaseData(CinemachinePanTilt.ReferenceFrames.World,
                    CinemachinePanTilt.RecenterTargetModes.TrackingTargetForward, false, false, true).SetName("World_TiltedWorldUp").Returns(null);
                yield return new TestCaseData(CinemachinePanTilt.ReferenceFrames.ParentObject,
                    CinemachinePanTilt.RecenterTargetModes.TrackingTargetForward, false, false, true).SetName("ParentObject_NoParent_TiltedWorldUp").Returns(null);
            }
        }

        [UnityTest, TestCaseSource(nameof(RecenterCases))]
        public IEnumerator RecenterTargetFacesTargetForward(
            CinemachinePanTilt.ReferenceFrames referenceFrame,
            CinemachinePanTilt.RecenterTargetModes recenterTarget,
            bool rotatedParent,
            bool separateLookAt,
            bool tiltedWorldUp)
        {
            if (tiltedWorldUp)
            {
                var worldUp = CreateGameObject("World Up");
                worldUp.transform.rotation = k_WorldUpRotation;
                m_Brain.WorldUpOverride = worldUp.transform;
            }

            var vcam = CreateGameObject("CM Vcam", typeof(CinemachineCamera), typeof(CinemachinePanTilt)).GetComponent<CinemachineCamera>();
            vcam.Priority.Value = 100;
            if (rotatedParent)
            {
                var parent = CreateGameObject("Parent");
                parent.transform.rotation = k_ParentRotation;
                vcam.transform.SetParent(parent.transform, false);
            }

            var target = CreateGameObject("Target").transform;
            target.SetPositionAndRotation(new Vector3(0, 0, 10), k_TargetRotation);
            vcam.Follow = target;
            vcam.LookAt = target;
            if (separateLookAt)
            {
                vcam.LookAt = CreateGameObject("LookAt Target").transform;
                vcam.LookAt.SetPositionAndRotation(new Vector3(5, 0, 10), k_LookAtRotation);
            }
            var recenterTransform = recenterTarget == CinemachinePanTilt.RecenterTargetModes.LookAtTargetForward
                ? vcam.LookAt : vcam.Follow;

            var panTilt = vcam.GetComponent<CinemachinePanTilt>();
            panTilt.ReferenceFrame = referenceFrame;
            panTilt.RecenterTarget = recenterTarget;
            yield return UpdateCinemachine();

            var recenter = panTilt.GetRecenterTarget();
            panTilt.PanAxis.Value = recenter.x;
            panTilt.TiltAxis.Value = recenter.y;
            yield return UpdateCinemachine();

            var cameraForward = vcam.State.RawOrientation * Vector3.forward;
            Assert.That(cameraForward, Is.EqualTo(recenterTransform.forward).Using(new Vector3EqualityComparer(1e-4f)));
        }
    }
}
