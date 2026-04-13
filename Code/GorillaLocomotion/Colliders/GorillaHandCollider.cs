#nullable enable
namespace GorillaLocomotion.Colliders;

public class GorillaHandCollider : Component
{
	private Vector3 _lastPosition = Vector3.Zero;
	private bool _isTouching;
	[Property] public required Collider? HandCollider = null;
	[Property] public bool DrawDebug = false;
	[Property] public required GameObject? Follower = null;

	/// <summary>
	/// Sets LastPosition to prevent
	/// </summary>
	protected override void OnAwake()
	{
		_lastPosition = WorldPosition;
	}

	/// <summary>
	/// Apply follower transform if necessary
	/// </summary>
	protected override void OnPreRender()
	{
		// if follower is null no need to apply transform
		if ( Follower == null )
			return;
		// if we're currently touching a surface let OnColliderUpdate handle it.
		if ( _isTouching )
			return;

		// if these are null don't worry about clamping just go ahead and set it.
		if ( GorillaPlayer.Instance == null || GorillaPlayer.Instance.Head == null )
		{
			Follower.WorldPosition = WorldPosition;
			return;
		}
		
		// initial target position
		Vector3 newPos = WorldPosition;

		// clamp to max hand distance
		if ( newPos.Distance( GorillaPlayer.Instance.Head.WorldPosition ) / 100 >
		     (GorillaPlayer.Instance.MaxHandDistance * GorillaPlayer.Instance.WorldScale.Length) )
			newPos = GorillaPlayer.Instance.Head.WorldPosition +
			         (newPos - GorillaPlayer.Instance.Head.WorldPosition).Normal *
			         (GorillaPlayer.Instance.MaxHandDistance * GorillaPlayer.Instance.WorldScale.Length) * 100;
		// apply transform
		Follower.WorldPosition = newPos;
	}

	/// <summary>
	/// calculate pushback
	/// </summary>
	public Vector3 OnColliderUpdate()
	{
		_isTouching = false;
		// if HandCollider is null we can't do calculations so just return.
		if (HandCollider == null)
			return Vector3.Zero;
		
		// initialize
		Vector3 pushback = Vector3.Zero;
		
		// draw the collision if enabled
		if ( DrawDebug )
			DrawDebugShape();
		
		// if player is null we can't do calculations so just return.
		if ( GorillaPlayer.Instance == null )
			return pushback;
		
		// get ready for cast
		SceneTraceResult result;
		Vector3 newFollowerPos = WorldPosition;

		// call this collider's shapecast function and check if it hit
		if ( (result = ShapeCast( _lastPosition, WorldPosition )).Hit )
		{
			// get initial pushback result
			pushback = result.EndPosition - WorldPosition;
			// apply sliding
			Vector3 projectedSlip;
			if (result.GameObject.GetComponent<GorillaSurface>() is {} surface)
				projectedSlip = Vector3.VectorPlaneProject( pushback, result.Normal ) * surface.SlipPercentage;
			else
				projectedSlip = Vector3.VectorPlaneProject(  pushback, result.Normal ) * GorillaPlayer.Instance.DefaultSlip;
			pushback -= projectedSlip;
			// second pass to prevent the slide from clipping into things (and to make sure other rigidbodies don't clip)
			if ( ( result = ShapeCast( _lastPosition, WorldPosition + pushback + result.Normal * 0.01f ) ).Hit )
				pushback = result.EndPosition - WorldPosition;
			// apply new follower position
			newFollowerPos = WorldPosition + pushback;
			// ensure OnPreRender doesn't override new follower pos
			_isTouching = true;
		}
		// set last position (we haven't applied pushback yet so we need to add it onto the current position)
		_lastPosition = WorldPosition + pushback;
		// apply new follower transform
		if (Follower != null)
			Follower.WorldPosition = newFollowerPos;
		
		return pushback;
	}

	// this shape's raycast
	public virtual SceneTraceResult ShapeCast(Vector3 from, Vector3 to)
	{
		SceneTraceResult result = Scene.Trace.Ray( from, to ).WithoutTags( GorillaPlayer.Instance.NoCollideTags )
			.UseHitPosition().Run();
		result.EndPosition += result.Normal * 0.01f;
		return result;
	}

	// debug draw
	public virtual void DrawDebugShape()
	{
		DebugOverlay.Line( _lastPosition, WorldPosition );
	}
}
