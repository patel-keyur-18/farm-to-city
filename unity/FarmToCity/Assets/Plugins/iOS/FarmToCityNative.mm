// The native calls the game needs on iOS: the system's Reduce Motion setting and a light haptic tap (ADR 0043 §9), and the memory
// iOS will still give the app, for the developer panel (ADR 0230 §2).
#import <UIKit/UIKit.h>
#import <os/proc.h>

extern "C"
{
    bool ftc_reduce_motion()
    {
        return UIAccessibilityIsReduceMotionEnabled();
    }

    long long ftc_memory_available()
    {
        return (long long)os_proc_available_memory();
    }

    void ftc_haptic_light()
    {
        UIImpactFeedbackGenerator *tap = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
        [tap impactOccurred];
    }
}
