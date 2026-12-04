#include <errno.h>
#include <stdio.h>

// Use an app-owned symbol so IL2CPP's generated signature cannot redeclare libc rename.
extern "C" int Port41AtomicRename(const char *source, const char *destination)
{
    if (rename(source, destination) == 0)
        return 0;
    return errno;
}
