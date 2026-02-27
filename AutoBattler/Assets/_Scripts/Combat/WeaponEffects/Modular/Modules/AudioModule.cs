using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Module that plays audio at specific timing.
    /// Supports 2D and 3D audio with pitch variation.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioModule", menuName = "Combat/Weapon Modules/Audio Module")]
    public class AudioModule : ModularWeaponModule
    {
        [Header("Audio Settings")]
        [Tooltip("Audio clip to play")]
        public AudioClip audioClip;
        
        [Tooltip("Volume")]
        [Range(0f, 1f)]
        public float volume = 0.8f;
        
        [Tooltip("Pitch")]
        [Range(0.5f, 2f)]
        public float pitch = 1f;
        
        [Tooltip("Random pitch variation")]
        [Range(0f, 0.5f)]
        public float pitchVariation = 0.1f;
        
        [Tooltip("3D spatial audio")]
        public bool use3D = true;
        
        [Tooltip("Audio type for categorization")]
        public WeaponAudioType audioType = WeaponAudioType.WeaponSound;
        
        [Header("Conditions")]
        [Tooltip("Only play if no other audio is playing")]
        public bool preventOverlap = false;
        
        [Tooltip("Interrupt other sounds when playing")]
        public bool interruptOthers = false;
        
        public override void Execute(ModularWeaponContext context)
        {
            if (audioClip == null || !context.canPlaySounds)
                return;
                
            PlayAudioWithVariation(context);
            
            Debug.Log($"[{moduleName}] Played audio: {audioClip.name}");
        }
        
        private void PlayAudioWithVariation(ModularWeaponContext context)
        {
            // Calculate final pitch with variation
            float finalPitch = pitch + Random.Range(-pitchVariation, pitchVariation);
            
            AudioSource audioSource = context.attacker.GetComponent<AudioSource>();
            
            // Check for overlap prevention
            if (preventOverlap && audioSource != null && audioSource.isPlaying)
            {
                Debug.Log($"[{moduleName}] Skipping audio due to overlap prevention");
                return;
            }
            
            // Interrupt others if requested
            if (interruptOthers && audioSource != null)
            {
                audioSource.Stop();
            }
            
            if (use3D && audioSource != null)
            {
                // Use existing AudioSource with 3D positioning
                float originalPitch = audioSource.pitch;
                audioSource.pitch = finalPitch;
                audioSource.PlayOneShot(audioClip, volume);
                
                // Restore original pitch after clip length
                context.attacker.StartCoroutine(RestorePitchAfterDelay(audioSource, originalPitch, audioClip.length / finalPitch));
            }
            else
            {
                // Use 2D audio or fallback
                if (use3D)
                {
                    AudioSource.PlayClipAtPoint(audioClip, context.attacker.transform.position, volume);
                }
                else
                {
                    // Create temporary 2D audio source
                    GameObject tempAudio = new GameObject($"TempAudio_{audioType}");
                    AudioSource tempSource = tempAudio.AddComponent<AudioSource>();
                    tempSource.clip = audioClip;
                    tempSource.volume = volume;
                    tempSource.pitch = finalPitch;
                    tempSource.spatialBlend = 0f; // 2D
                    tempSource.Play();
                    
                    Object.Destroy(tempAudio, audioClip.length / finalPitch + 0.1f);
                }
            }
        }
        
        private System.Collections.IEnumerator RestorePitchAfterDelay(AudioSource source, float originalPitch, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (source != null)
            {
                source.pitch = originalPitch;
            }
        }
        
        public override bool CanExecute(ModularWeaponContext context)
        {
            return base.CanExecute(context) && audioClip != null;
        }
    }
    
    /// <summary>
    /// Types of audio for organization
    /// </summary>
    public enum WeaponAudioType
    {
        WeaponSound,        // Weapon-specific sounds (swing, release, etc.)
        ImpactSound,        // Hit/impact sounds
        EnvironmentalSound, // Environmental audio
        UISound,            // User interface sounds
        VoiceSound          // Character voices
    }
}