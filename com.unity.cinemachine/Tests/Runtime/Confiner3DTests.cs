#if CINEMACHINE_PHYSICS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Unity.Cinemachine.Tests
{
    [TestFixture]
    public class Confiner3DTests : CinemachineRuntimeTimeInvariantFixtureBase
    {
        static readonly Vector3 k_CameraPosition = new(20, 1, -4);

        CinemachineCamera m_Vcam;
        CinemachineConfiner3D m_Confiner;
        BoxCollider m_Volume;

        [SetUp]
        public override void SetUp()
        {
            base.SetUp();

            m_Vcam = CreateGameObject("CM Vcam", typeof(CinemachineCamera), typeof(CinemachineConfiner3D)).GetComponent<CinemachineCamera>();
            m_Vcam.Priority.Value = 100;
            m_Vcam.transform.position = k_CameraPosition;
            m_Confiner = m_Vcam.GetComponent<CinemachineConfiner3D>();
            m_Confiner.SlowingDistance = 5;

            var volume = CreatePrimitive(PrimitiveType.Cube);
            volume.transform.SetPositionAndRotation(k_CameraPosition, Quaternion.identity);
            volume.transform.localScale = new Vector3(20, 20, 20);
            m_Volume = volume.GetComponent<BoxCollider>();
        }

        [UnityTest]
        public IEnumerator AssigningBoundingVolumeAtRuntimeKeepsCameraInPlace()
        {
            yield return WaitForOnePhysicsFrame();
            yield return UpdateCinemachine();
            yield return UpdateCinemachine();
            Assert.That(m_Vcam.State.GetFinalPosition(), Is.EqualTo(k_CameraPosition).Using(m_Vector3EqualityComparer));

            m_Confiner.BoundingVolume = m_Volume;
            yield return UpdateCinemachine();
            Assert.That(m_Vcam.State.GetFinalPosition(), Is.EqualTo(k_CameraPosition).Using(m_Vector3EqualityComparer));
        }

        [UnityTest]
        public IEnumerator ReassigningBoundingVolumeAtRuntimeKeepsCameraInPlace()
        {
            m_Confiner.BoundingVolume = m_Volume;
            var startPosition = k_CameraPosition + new Vector3(6, 0, 0);
            m_Vcam.transform.position = startPosition;
            yield return WaitForOnePhysicsFrame();
            yield return UpdateCinemachine();
            yield return UpdateCinemachine();
            Assert.That(m_Vcam.State.GetFinalPosition(), Is.EqualTo(startPosition).Using(m_Vector3EqualityComparer));

            m_Confiner.BoundingVolume = null;
            var newPosition = k_CameraPosition + new Vector3(9.5f, 0, 0);
            m_Vcam.transform.position = newPosition;
            yield return UpdateCinemachine();
            Assert.That(m_Vcam.State.GetFinalPosition(), Is.EqualTo(newPosition).Using(m_Vector3EqualityComparer));

            m_Confiner.BoundingVolume = m_Volume;
            yield return UpdateCinemachine();
            Assert.That(m_Vcam.State.GetFinalPosition(), Is.EqualTo(newPosition).Using(m_Vector3EqualityComparer));
        }

        [UnityTest]
        public IEnumerator ReenablingConfinerAtRuntimeKeepsCameraInPlace()
        {
            m_Confiner.BoundingVolume = m_Volume;
            m_Vcam.transform.position = k_CameraPosition + new Vector3(6, 0, 0);
            yield return WaitForOnePhysicsFrame();
            yield return UpdateCinemachine();
            yield return UpdateCinemachine();

            m_Confiner.enabled = false;
            var newPosition = k_CameraPosition + new Vector3(9.5f, 0, 0);
            m_Vcam.transform.position = newPosition;
            yield return UpdateCinemachine();
            Assert.That(m_Vcam.State.GetFinalPosition(), Is.EqualTo(newPosition).Using(m_Vector3EqualityComparer));

            m_Confiner.enabled = true;
            yield return UpdateCinemachine();
            Assert.That(m_Vcam.State.GetFinalPosition(), Is.EqualTo(newPosition).Using(m_Vector3EqualityComparer));
        }

        [UnityTest]
        public IEnumerator RemovingBoundingVolumeClearsDisplacement()
        {
            m_Confiner.BoundingVolume = m_Volume;
            m_Vcam.transform.position = k_CameraPosition + new Vector3(15, 0, 0);
            yield return WaitForOnePhysicsFrame();
            yield return UpdateCinemachine();
            Assert.IsTrue(m_Confiner.CameraWasDisplaced(m_Vcam));

            m_Confiner.BoundingVolume = null;
            yield return UpdateCinemachine();
            Assert.IsFalse(m_Confiner.CameraWasDisplaced(m_Vcam));
        }
    }
}
#endif
