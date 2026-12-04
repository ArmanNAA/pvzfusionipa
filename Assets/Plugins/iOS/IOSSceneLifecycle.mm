#if UNITY_VERSION_VER == 2022 && UNITY_VERSION_MAJ == 3 && UNITY_VERSION_MIN == 62

#import <UIKit/UIKit.h>
#import "UnityAppController.h"

// These methods are implemented by the Unity 2022.3.62f1 iOS export.
@interface UnityAppController (IOSSceneLifecycleStartup)
- (void)initUnityWithApplication:(UIApplication*)application;
- (UIWindowScene*)pickStartupWindowScene:(NSSet<UIScene*>*)scenes;
@end

@interface IOSSceneAppController : UnityAppController
@property (nonatomic, weak) UIWindowScene* startupScene;
- (void)connectWindowScene:(UIWindowScene*)windowScene;
@end

IMPL_APP_CONTROLLER_SUBCLASS(IOSSceneAppController)

@implementation IOSSceneAppController

- (void)initUnityWithApplication:(UIApplication*)application
{
    // UIKit supplies the window scene after didFinishLaunchingWithOptions.
    if (self.startupScene != nil)
        [super initUnityWithApplication: application];
}

- (UIWindowScene*)pickStartupWindowScene:(NSSet<UIScene*>*)scenes
{
    return self.startupScene;
}

- (void)connectWindowScene:(UIWindowScene*)windowScene
{
    self.startupScene = windowScene;
    if (self.window == nil)
    {
        [self initUnityWithApplication: UIApplication.sharedApplication];
    }
    else if (self.window.windowScene != windowScene)
    {
        self.window.windowScene = windowScene;
        [self.window makeKeyAndVisible];
    }
}

@end

@interface IOSSceneLifecycleDelegate : UIResponder<UIWindowSceneDelegate>
@property (nonatomic, strong) UIWindow* window;
@end

@implementation IOSSceneLifecycleDelegate

- (void)scene:(UIScene*)scene willConnectToSession:(UISceneSession*)session options:(UISceneConnectionOptions*)options
{
    if (![scene isKindOfClass: UIWindowScene.class])
        return;

    IOSSceneAppController* controller = (IOSSceneAppController*)GetAppController();
    [controller connectWindowScene: (UIWindowScene*)scene];
    self.window = controller.window;
}

- (void)sceneWillEnterForeground:(UIScene*)scene
{
    [GetAppController() applicationWillEnterForeground: UIApplication.sharedApplication];
}

- (void)sceneDidBecomeActive:(UIScene*)scene
{
    [GetAppController() applicationDidBecomeActive: UIApplication.sharedApplication];
}

- (void)sceneWillResignActive:(UIScene*)scene
{
    [GetAppController() applicationWillResignActive: UIApplication.sharedApplication];
}

- (void)sceneDidEnterBackground:(UIScene*)scene
{
    [GetAppController() applicationDidEnterBackground: UIApplication.sharedApplication];
}

@end

#endif
