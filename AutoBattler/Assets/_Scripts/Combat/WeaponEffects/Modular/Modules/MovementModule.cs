using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Module that handles character movement during attacks.
    /// Perfect for lunge attacks, charges, dashes, and repositioning abilities.
    /// Moves the attacker in XY plane only - no rotation or Z-axis changes.
    /// </summary>
    [CreateAssetMenu(fileName = "MovementModule", menuName = "Combat/Weapon Modules/Movement Module")]
    public class MovementModule : ModularWeaponModule
    {
        [Header("Movement Type")]
        [Tooltip("Type of movement to perform")]
        public MovementType movementType = MovementType.LungeToward;
        
        [Header("Movement Settings")]
        [Tooltip("Distance to move (or percentage for LungeToward)")]
        public float movementDistance = 2f;
        
        [Tooltip("Movement speed (units per second)")]
        public float movementSpeed = 8f;
        
        [Tooltip("Movement duration (overrides speed if > 0)")]
        public float movementDuration = 0f;
        
        [Header("Positioning")]
        [Tooltip("Stop this distance from target (for LungeToward)")]
        public float stopDistance = 1f;
        
        [Tooltip("Per-axis blend between attacker (0) and target/move result (1). X=0,Y=0 => stay in place; X=1,Y=0 => use target X, keep attacker Y.")]
        public Vector2 axisMultiplier = new Vector2(1f, 1f);
        
        [Tooltip("Movement direction offset (for directional moves) - XY only")]
        public Vector2 directionOffset = Vector2.zero;
        
        [Header("Animation Curve")]
        [Tooltip("Movement animation curve (ease in/out, etc.)")]
        public AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        
        [Header("Return Movement")]
        [Tooltip("Return to original position after movement")]
        public bool returnToOriginalPosition = false;
        
        [Tooltip("Delay before returning (seconds)")]
        public float returnDelay = 0.5f;
        
        [Tooltip("Return speed multiplier")]
        public float returnSpeedMultiplier = 1.5f;
        
        [Header("Effects")]
        [Tooltip("Effect to spawn at start position")]
        public GameObject startEffect;
        
        [Tooltip("Effect to spawn at end position")]
        public GameObject endEffect;
        
        [Tooltip("Sound to play when movement starts")]
        public AudioClip movementSound;
        
        [Tooltip("Volume for movement sound")]
        [Range(0f, 1f)]
        public float soundVolume = 0.8f;
        
        public override void Execute(ModularWeaponContext context)
        {
            if (context.attacker == null)
                return;
            
            // Play movement sound
            if (movementSound != null && context.canPlaySounds)
            {
                PlayAudio(context, movementSound, soundVolume);
            }
            
            // Spawn start effect
            if (startEffect != null && context.canShowEffects)
            {
                SpawnEffect(context.attacker.transform.position, startEffect);
            }
            
            // Start movement coroutine
            context.attacker.StartCoroutine(ExecuteMovement(context));
            
            Debug.Log($"[{moduleName}] Starting {movementType} movement for {context.attacker.actorName}");
        }
        
        private System.Collections.IEnumerator ExecuteMovement(ModularWeaponContext context)
        {
            Vector3 startPosition = context.attacker.transform.position;
            Vector3 targetPosition = CalculateTargetPosition(context, startPosition);
            
            // Calculate movement parameters (XY distance only)
            Vector2 startPos2D = new Vector2(startPosition.x, startPosition.y);
            Vector2 targetPos2D = new Vector2(targetPosition.x, targetPosition.y);
            float distance = Vector2.Distance(startPos2D, targetPos2D);
            float duration = movementDuration > 0 ? movementDuration : distance / movementSpeed;
            
            // Perform the movement (XY only)
            yield return MoveToPositionXY(context.attacker.transform, startPosition, targetPosition, duration);
            
            // Spawn end effect
            if (endEffect != null && context.canShowEffects)
            {
                SpawnEffect(context.attacker.transform.position, endEffect);
            }
            
            // Handle return movement
            if (returnToOriginalPosition)
            {
                if (returnDelay > 0)
                {
                    yield return new WaitForSeconds(returnDelay);
                }
                
                float returnDuration = duration / returnSpeedMultiplier;
                yield return MoveToPositionXY(context.attacker.transform, 
                                            context.attacker.transform.position, 
                                            startPosition, 
                                            returnDuration);
            }
            
            Debug.Log($"[{moduleName}] Movement complete for {context.attacker.actorName}");
        }
        
        private Vector3 CalculateTargetPosition(ModularWeaponContext context, Vector3 startPosition)
        {
            Vector3 targetPos = context.target.transform.position;
            
            // Work in 2D space (XY plane)
            Vector2 startPos2D = new Vector2(startPosition.x, startPosition.y);
            Vector2 targetPos2D = new Vector2(targetPos.x, targetPos.y);
            Vector2 resultPos2D = startPos2D;
            
            switch (movementType)
            {
                case MovementType.LungeToward:
                    // Move toward target, stopping at stopDistance
                    Vector2 direction = (targetPos2D - startPos2D).normalized;
                    float maxDistance = Vector2.Distance(startPos2D, targetPos2D) - stopDistance;
                    float actualDistance = Mathf.Min(movementDistance, maxDistance);
                    resultPos2D = startPos2D + direction * actualDistance;
                    break;
                    
                case MovementType.DashPast:
                    // Dash past the target
                    Vector2 pastDirection = (targetPos2D - startPos2D).normalized;
                    resultPos2D = targetPos2D + pastDirection * movementDistance;
                    break;
                    
                case MovementType.CircleAround:
                    // Move in a circle around target (perpendicular direction)
                    Vector2 toTarget = (targetPos2D - startPos2D).normalized;
                    Vector2 perpendicular = new Vector2(-toTarget.y, toTarget.x); // Rotate 90 degrees
                    resultPos2D = startPos2D + perpendicular * movementDistance;
                    break;
                    
                case MovementType.BackStep:
                    // Step backward from target
                    Vector2 backDirection = (startPos2D - targetPos2D).normalized;
                    resultPos2D = startPos2D + backDirection * movementDistance;
                    break;
                    
                case MovementType.Directional:
                    // Move in a specific direction (using directionOffset)
                    Vector2 worldDirection = directionOffset.normalized;
                    resultPos2D = startPos2D + worldDirection * movementDistance;
                    break;
                    
                default:
                    resultPos2D = startPos2D;
                    break;
            }
            
            // Blend per-axis between attacker start and computed result using axisMultiplier
            // axisMultiplier.x/y: 0 = keep attacker axis, 1 = use result axis, values in between = interpolate
            resultPos2D = new Vector2(
                Mathf.Lerp(startPos2D.x, resultPos2D.x, axisMultiplier.x),
                Mathf.Lerp(startPos2D.y, resultPos2D.y, axisMultiplier.y)
            );
            
            // Return 3D position with preserved Z coordinate
            return new Vector3(resultPos2D.x, resultPos2D.y, startPosition.z);
        }
        
        private System.Collections.IEnumerator MoveToPositionXY(Transform actorTransform, Vector3 startPos, Vector3 endPos, float duration)
        {
            float elapsed = 0f;
            
            // Store original Z position to maintain it
            float originalZ = startPos.z;
            
            // Work with 2D positions
            Vector2 startPos2D = new Vector2(startPos.x, startPos.y);
            Vector2 endPos2D = new Vector2(endPos.x, endPos.y);
            
            while (elapsed < duration)
            {
                float progress = elapsed / duration;
                float curveValue = movementCurve.Evaluate(progress);
                
                // Interpolate only in XY plane
                Vector2 currentPos2D = Vector2.Lerp(startPos2D, endPos2D, curveValue);
                
                // Apply position with preserved Z coordinate
                actorTransform.position = new Vector3(currentPos2D.x, currentPos2D.y, originalZ);
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Ensure we end up exactly at the target position (XY only, preserve Z)
            actorTransform.position = new Vector3(endPos2D.x, endPos2D.y, originalZ);
        }
        
        public override bool CanExecute(ModularWeaponContext context)
        {
            return base.CanExecute(context) && 
                   context.attacker != null && 
                   context.target != null &&
                   context.attacker.transform != null;
        }
    }
    
    /// <summary>
    /// Types of movement patterns available (2D XY plane only)
    /// </summary>
    public enum MovementType
    {
        [Tooltip("Lunge toward the target, stopping at a safe distance")]
        LungeToward,
        
        [Tooltip("Dash past the target to the other side")]
        DashPast,
        
        [Tooltip("Move in a circle around the target (perpendicular)")]
        CircleAround,
        
        [Tooltip("Step backward away from the target")]
        BackStep,
        
        [Tooltip("Move in a specific direction (uses directionOffset)")]
        Directional
    }
}