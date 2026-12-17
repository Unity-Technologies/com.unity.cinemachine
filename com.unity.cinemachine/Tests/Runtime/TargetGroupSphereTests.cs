using NUnit.Framework;
using UnityEngine;

namespace Unity.Cinemachine.Tests
{
    [TestFixture]
    public class TargetGroupSphereTests : CinemachineRuntimeFixtureBase
    {
        CinemachineTargetGroup CreateGroup(params (Vector3 position, float radius)[] members)
        {
            var group = CreateGameObject("Group", typeof(CinemachineTargetGroup)).GetComponent<CinemachineTargetGroup>();
            foreach (var (position, radius) in members)
            {
                var t = CreateGameObject("Member").transform;
                t.position = position;
                group.AddMember(t, 1, radius);
            }
            group.DoUpdate();
            return group;
        }

        static void AssertContainsAllMembers(CinemachineTargetGroup group)
        {
            var sphere = group.Sphere;
            for (int i = 0; i < group.Targets.Count; ++i)
            {
                var member = group.GetWeightedBoundsForMember(i);
                var reach = (member.position - sphere.position).magnitude + member.radius;
                Assert.That(reach, Is.LessThanOrEqualTo(sphere.radius + 1e-4f), "Member " + i);
            }
        }

        [Test]
        public void Sphere_TwoSymmetricMembersWithRadius_IsCenteredAndContainsMembers()
        {
            var group = CreateGroup((Vector3.zero, 0.5f), (new Vector3(10, 0, 0), 0.5f));

            Assert.That(group.Sphere.position, Is.EqualTo(new Vector3(5, 0, 0)).Using(m_Vector3EqualityComparer));
            Assert.That(group.Sphere.radius, Is.EqualTo(5.5f).Using(m_FloatEqualityComparer));
            AssertContainsAllMembers(group);
        }

        [Test]
        public void Sphere_MembersOfDifferentRadii_ContainsAllMembers()
        {
            var group = CreateGroup(
                (Vector3.zero, 0.5f),
                (new Vector3(10, 0, 0), 2f),
                (new Vector3(-3, 4, 2), 1f),
                (new Vector3(1, 1, 1), 5f));

            AssertContainsAllMembers(group);
        }

        [Test]
        public void Sphere_ConcentricMembers_ContainsLargerMember()
        {
            var group = CreateGroup((Vector3.zero, 0.5f), (Vector3.zero, 3f));

            Assert.That(group.Sphere.radius, Is.EqualTo(3f).Using(m_FloatEqualityComparer));
            AssertContainsAllMembers(group);
        }
    }
}
