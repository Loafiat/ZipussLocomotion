namespace GorillaLocomotion.Colliders;

public class GorillaBoxCollider : GorillaHandCollider
{
	public override SceneTraceResult ShapeCast( Vector3 from, Vector3 to )
	{
		BBox bounds = ((BoxCollider)HandCollider).GetWorldBounds();
		SceneTraceResult result = Scene.Trace.Box( bounds.Size, from, to )
			.WithoutTags( GorillaPlayer.Instance.NoCollideTags ).UseHitPosition().Run();
		result.EndPosition += result.Normal * 0.01f;
		return result;
	}

	public override void DrawDebugShape()
	{
		DebugOverlay.Box( ((BoxCollider)HandCollider).GetWorldBounds() );
	}
}
