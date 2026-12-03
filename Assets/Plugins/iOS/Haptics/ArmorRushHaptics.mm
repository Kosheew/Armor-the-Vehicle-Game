// Core Haptics for the board (BoardHaptics.cs): transients with a set intensity and sharpness, and the shredder
// as one pattern of evenly spaced transients that the haptic engine times itself, instead of one call per pulse
// from the game loop. Everything fails soft: a missing engine just makes the calls no-ops, and the managed side
// falls back to UIImpactFeedbackGenerator when ArmorRushHapticsAvailable() says 0.

#import <Foundation/Foundation.h>
#import <CoreHaptics/CoreHaptics.h>

static CHHapticEngine *sEngine = nil;
static id<CHHapticPatternPlayer> sGrindPlayer = nil;
static BOOL sChecked = NO;
static BOOL sSupported = NO;

static BOOL EnsureEngine(void)
{
    if (@available(iOS 13.0, *))
    {
        if (!sChecked)
        {
            sChecked = YES;
            sSupported = CHHapticEngine.capabilitiesForHardware.supportsHaptics;
        }
        if (!sSupported) return NO;

        if (sEngine == nil)
        {
            NSError *error = nil;
            sEngine = [[CHHapticEngine alloc] initAndReturnError:&error];
            if (sEngine == nil || error != nil) { sEngine = nil; return NO; }
            sEngine.playsHapticsOnly = YES;
            sEngine.autoShutdownEnabled = YES;
            // the system stops the engine on interruptions (backgrounding, audio session changes); a later call
            // starts it again, and a reset drops the players that belonged to the old engine
            sEngine.resetHandler = ^{ sGrindPlayer = nil; [sEngine startAndReturnError:nil]; };
            sEngine.stoppedHandler = ^(CHHapticEngineStoppedReason reason) { sGrindPlayer = nil; };
        }
        NSError *startError = nil;
        [sEngine startAndReturnError:&startError];
        return startError == nil;
    }
    return NO;
}

API_AVAILABLE(ios(13.0)) static CHHapticEvent *Transient(float intensity, float sharpness, NSTimeInterval time)
{
    return [[CHHapticEvent alloc]
        initWithEventType:CHHapticEventTypeHapticTransient
               parameters:@[
                   [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:intensity],
                   [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:sharpness]
               ]
             relativeTime:time];
}

API_AVAILABLE(ios(13.0)) static id<CHHapticPatternPlayer> PlayEvents(NSArray<CHHapticEvent *> *events)
{
    NSError *error = nil;
    CHHapticPattern *pattern = [[CHHapticPattern alloc] initWithEvents:events parameters:@[] error:&error];
    if (pattern == nil || error != nil) return nil;
    id<CHHapticPatternPlayer> player = [sEngine createPlayerWithPattern:pattern error:&error];
    if (player == nil || error != nil) return nil;
    [player startAtTime:CHHapticTimeImmediate error:&error];
    return error == nil ? player : nil;
}

API_AVAILABLE(ios(13.0)) static void StopGrind(void)
{
    if (sGrindPlayer != nil)
    {
        [sGrindPlayer stopAtTime:CHHapticTimeImmediate error:nil];
        sGrindPlayer = nil;
    }
}

extern "C" {

// int, not bool: C#'s default bool marshalling reads four bytes (see GemSagaStoreReview.mm).
int ArmorRushHapticsAvailable()
{
    return EnsureEngine() ? 1 : 0;
}

void ArmorRushHapticsTransient(float intensity, float sharpness)
{
    if (@available(iOS 13.0, *))
    {
        if (!EnsureEngine()) return;
        PlayEvents(@[ Transient(intensity, sharpness, 0) ]);
    }
}

// A blocked tap: two hits, the second stronger. Replaces a shredder pattern that is playing (the managed side
// restarts it afterwards).
void ArmorRushHapticsPair(float firstIntensity, float secondIntensity, float gapSeconds, float sharpness)
{
    if (@available(iOS 13.0, *))
    {
        if (!EnsureEngine()) return;
        StopGrind();
        PlayEvents(@[ Transient(firstIntensity, sharpness, 0), Transient(secondIntensity, sharpness, gapSeconds) ]);
    }
}

// The shredder: one transient every intervalSeconds for durationSeconds, replacing any shredder pattern already
// playing (the managed side passes the remaining time of the longest grind).
void ArmorRushHapticsPulses(float intensity, float sharpness, float intervalSeconds, float durationSeconds)
{
    if (@available(iOS 13.0, *))
    {
        if (!EnsureEngine() || intervalSeconds <= 0 || durationSeconds <= 0) return;
        StopGrind();
        NSMutableArray<CHHapticEvent *> *events = [NSMutableArray array];
        for (NSTimeInterval t = 0; t < durationSeconds && events.count < 64; t += intervalSeconds)
            [events addObject:Transient(intensity, sharpness, t)];
        sGrindPlayer = PlayEvents(events);
    }
}

void ArmorRushHapticsStop()
{
    if (@available(iOS 13.0, *))
    {
        StopGrind();
    }
}

}
