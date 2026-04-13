#nullable enable
using GorillaLocomotion.Colliders;

namespace GorillaLocomotion;

/// <summary>
/// A rewritten version of GorillaLocomotion for S&amp;box
/// </summary>
public class GorillaPlayer : Component
{
	/// <summary>
	/// This is a private field for setting the player instance use GorillaPlayer.Instance instead.
	/// </summary>
	private static GorillaPlayer? _instance;

	/// <summary>
	/// Manages the local GorillaPlayer Physics.
	/// </summary>
	public static GorillaPlayer? Instance => _instance;
	
	/// <summary>
	/// Whether the rig was touching a surface last fixed update.
	/// </summary>
	public bool WasTouching;

	/// <summary>
	/// The rigidbody of the player rig.
	/// </summary>
	[RequireComponent, Property] public required Rigidbody PlayerRigidBody { get; set; }

	/// <summary>
	/// Objects with these tags won't be considered in locomotion physics calculations, collider rules still apply
	/// </summary>
	[Property] public required TagSet NoCollideTags = new();
	
	/// <summary>
	/// The head (not in additional colliders since it should always exist in GorillaLocomotion)
	/// </summary>
	[Property] public required GorillaHandCollider? Head = null;
	
	/// <summary>
	/// The left hand (not in additional colliders since it should always exist in GorillaLocomotion)
	/// </summary>
	[Property] public required GorillaHandCollider? LeftHand = null;
	
	/// <summary>
	/// The right hand (not in additional colliders since it should always exist in GorillaLocomotion)
	/// </summary>
	[Property] public required GorillaHandCollider? RightHand = null;

	/// <summary>
	/// Max distance hands can be from head. (doesn't affect additional colliders)
	/// </summary>
	[Property] public float MaxHandDistance = 2f;

	/// <summary>
	/// Max velocity the player can travel at.
	/// </summary>
	[Property] public float MaxVelocity = 6.5f;
	
	/// <summary>
	/// Multiplier applied to pushback force.
	/// </summary>
	[Property] public float SpeedMultiplier = 1.1f;

	/// <summary>
	/// Additional, external colliders for items attached to the player.
	/// </summary>
	[Property] public required List<GorillaHandCollider?> AdditionalColliders = new();

	/// <summary>
	/// How many frames the locomotion should average for applying velocity to the player.
	/// </summary>
	[Property] public int VelocityHistoryLength = 2;

	/// <summary>
	/// How slippery surfaces are by default
	/// </summary>
	[Property] [Range(0.001f, 1)] public float DefaultSlip = 0.1f;
	
	/// <summary>
	/// The accumulated Velocity to be averaged for this swing. (see VelocityHistoryLength for the length of this list)
	/// </summary>
	public List<Vector3> AccumulatedVelocity = new();

	/// <summary>
	/// The accumulated locomotion pushback from this frame, on fixed update this will apply a force to the rig moving it away from the object you're touching to correct for collision.
	/// </summary>
	private readonly List<Vector3> _accumulativePushback = new();

	/// <summary>
	/// Set the instance.
	/// </summary>
	protected override void OnAwake() => _instance = this;

	/// <summary>
	/// calculate locomotion
	/// </summary>
	protected override void OnFixedUpdate()
	{
		// These colliders are required by default
		if ( LeftHand == null || RightHand == null || Head == null )
		{
			Log.Warning( "Required collider is null." );
			return;
		}
		// clear accumulative pushback for new frame
		_accumulativePushback.Clear();
		// Clamp hand distance.
		if (LeftHand.WorldPosition.Distance( Head.WorldPosition ) / 100 > (MaxHandDistance * WorldScale.Length))
			LeftHand.WorldPosition = Head.WorldPosition + (LeftHand.WorldPosition - Head.WorldPosition).Normal * (MaxHandDistance * WorldScale.Length) * 100;
		if (RightHand.WorldPosition.Distance( Head.WorldPosition ) / 100 > (MaxHandDistance * WorldScale.Length))
			RightHand.WorldPosition = Head.WorldPosition + (RightHand.WorldPosition - Head.WorldPosition).Normal * (MaxHandDistance * WorldScale.Length) * 100;
		// get pushback force for all additional colliders
		foreach ( GorillaHandCollider? hand in AdditionalColliders )
		{
			if (hand == null)
				continue;
			Vector3 pushback = hand.OnColliderUpdate();
			if ( pushback != Vector3.Zero )
				_accumulativePushback.Add( pushback );
		}
		// get pushback force for right hand
		Vector3 rightPushback = RightHand.OnColliderUpdate();
		if ( rightPushback != Vector3.Zero )
			_accumulativePushback.Add( rightPushback );
		// get pushback force for left hand
		Vector3 leftPushback = LeftHand.OnColliderUpdate();
		if ( leftPushback != Vector3.Zero )
			_accumulativePushback.Add( leftPushback );
		// process pushback and calculate touching
		bool touching = false;
		if ( _accumulativePushback.Count > 0 )
		{
			// if we're applying force we must be touching something
			touching = true;
			// average pushback from all sources
			Vector3 average = new Vector3();
			foreach ( Vector3 pushbackForce in _accumulativePushback )
				average += pushbackForce;
			average /= _accumulativePushback.Count;
			// add new force to accumulated velocity
			AccumulatedVelocity.Add( average );
			if ( AccumulatedVelocity.Count > VelocityHistoryLength )
				AccumulatedVelocity.RemoveAt(0);
			// apply pushback
			WorldPosition += average;
			// ensure no movement while touching ground
			PlayerRigidBody.Velocity = Vector3.Zero;
		}
		// apply head pushback now since it changes the position, doing this later will cancel our velocity.
		Vector3 headPushback = Head.OnColliderUpdate();
		if ( headPushback != Vector3.Zero )
			WorldPosition += headPushback;
		// if we touched a surface this frame clear the accumulated velocity, both so we don't apply any force, and so we get new data for the next swing.
		if (!WasTouching && touching)
			AccumulatedVelocity.Clear();
		// if we let go of a surface this frame apply the accumulated velocity.
		if ( !touching && WasTouching && AccumulatedVelocity.Count > 0 )
		{
			// ensure rigidbody can accept force
			PlayerRigidBody.Sleeping = false;
			// average the accumulated velocity
			Vector3 average = new Vector3();
			foreach ( Vector3 velocity in AccumulatedVelocity )
				average += velocity;
			average /= AccumulatedVelocity.Count;
			// cap max velocity
			if ( average.Length * SpeedMultiplier > MaxVelocity * WorldScale.Length )
				average = average.Normal * (MaxVelocity * WorldScale);
			// set player velocity
			PlayerRigidBody.Velocity = average * SpeedMultiplier * 100;
			// reset accumulated velocity
			AccumulatedVelocity.Clear();
		}
		// set WasTouching for next frame
		WasTouching = touching;
	}
}
