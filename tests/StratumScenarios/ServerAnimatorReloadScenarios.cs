using Atlas.Api;
using Atlas.XUnit;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Xunit;

namespace StratumScenarios;

/// <summary>
/// Regression for #430: duplicate server animator reloads must not allocate a second pose tree.
/// </summary>
public class ServerAnimatorReloadScenarios : AtlasScenarioBase
{
	[AtlasScenario(TimeoutMs = 120_000)]
	public async Task ServerAnimator_Should_ReusePoseTree_When_ShapeReloadsUnchanged()
	{
		ITestPlayer player = await World.JoinPlayer("anim-reload");
		await player.TeleportTo(World.Spawn);
		await World.Ticks(10);

		Entity entity = player.Entity;
		AnimatorBase firstAnimator = Assert.IsAssignableFrom<AnimatorBase>(entity.AnimManager.Animator);
		int poseCount = CountElementPoses(firstAnimator.RootPoses);
		Assert.True(poseCount > 0, "expected a pose tree on the player animator");

		Shape shape = entity.Properties.Client.LoadedShapeForEntity;
		Assert.NotNull(shape);

		IAnimator reloaded = entity.AnimManager.LoadAnimator(
			World.Api,
			entity,
			shape,
			entity.AnimManager.Animator?.Animations,
			entity.requirePosesOnServer,
			null,
			"head");
		var secondAnimator = Assert.IsAssignableFrom<AnimatorBase>(reloaded);
		Assert.Same(firstAnimator.RootPoses, secondAnimator.RootPoses);
		Assert.Equal(poseCount, CountElementPoses(secondAnimator.RootPoses));
	}

	private static int CountElementPoses(List<ElementPose>? poses)
	{
		if (poses == null || poses.Count == 0)
		{
			return 0;
		}

		int count = poses.Count;
		for (int i = 0; i < poses.Count; i++)
		{
			ElementPose pose = poses[i];
			if (pose.ChildElementPoses != null)
			{
				count += CountElementPoses(pose.ChildElementPoses);
			}
		}

		return count;
	}
}