namespace GorillaLocomotion.Colliders;

public class GorillaSphereCollider : GorillaHandCollider
{
	/// <summary>
	///	Scaling applied to the spherecast to correct for differences in sphere size to radius.
	/// </summary>
	public const float MagicScale = 26f/45f;
	
	public override SceneTraceResult ShapeCast( Vector3 from, Vector3 to )
	{
		return Scene.Trace
			.Sphere( ((SphereCollider)HandCollider).Radius * HandCollider.WorldScale.Length * MagicScale, from,
				to ).WithoutTags( GorillaPlayer.Instance.NoCollideTags ).UseHitPosition().Run();
	}

	public override void DrawDebugShape()
	{
		DebugOverlay.Sphere( new Sphere( WorldPosition, ((SphereCollider)HandCollider).Radius * HandCollider.WorldScale.Length * MagicScale ) );
	}
}
