using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;

namespace DrakshaMdm
{
    internal class LockService
    {
        public Boolean LockFolder(string folderPath)
        {

            var dirInfo = new DirectoryInfo(folderPath);
            var security = new DirectorySecurity();

            // 1. ALLOW SYSTEM (prevent Windows from breaking)
            security.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Allow));

            // 2. DENY Everyone (blocks admin and all users)
            security.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Deny));

            // 3. Apply ACL and replace existing permissions
            dirInfo.SetAccessControl(security);
            return true;
        }
    }
}
