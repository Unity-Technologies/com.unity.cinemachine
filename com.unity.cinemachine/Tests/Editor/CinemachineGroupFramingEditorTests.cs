using System.Reflection;
using NUnit.Framework;
using Unity.Cinemachine.Editor;
using UnityEditor;

namespace Unity.Cinemachine.Tests.Editor
{
    [TestFixture]
    public class CinemachineGroupFramingEditorTests : CinemachineFixtureBase
    {
        // UUM-163802
        [TestCase(false)]
        [TestCase(true)]
        public void DrawGizmosDoesNotThrow(bool withCinemachineCamera)
        {
            var go = withCinemachineCamera
                ? CreateGameObject("Group Framing", typeof(CinemachineCamera), typeof(CinemachineGroupFraming))
                : CreateGameObject("Group Framing", typeof(CinemachineGroupFraming));
            var framing = go.GetComponent<CinemachineGroupFraming>();
            var drawGizmos = typeof(CinemachineGroupFramingEditor).GetMethod(
                "DrawGroupComposerGizmos", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(drawGizmos, Is.Not.Null);

            Assert.DoesNotThrow(() => drawGizmos.Invoke(
                null, new object[] { framing, GizmoType.Active | GizmoType.InSelectionHierarchy }));
        }
    }
}
