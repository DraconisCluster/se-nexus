using NexusAPI.Messages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static NexusAPI.Messages.HealthCheckMsg;

namespace NGController.Utils
{
    public class HealthCheckUtils
    {

        public static void CompareIdentityLists(List<HealthCheckMsg> serverLists, StringBuilder sb)
        {
            if (serverLists == null || serverLists.Count < 2)
            {
                sb.AppendLine("Not enough lists to compare.");
                return;
            }

            // Use the first list as the reference
            var referenceList = serverLists[0].identityHealths;
            HashSet<IdentityHealth> referenceSet = referenceList.ToHashSet();

            bool allListsMatch = true;

            // Compare the reference list with each subsequent list
            for (int i = 0; i < serverLists.Count; i++)
            {
                var currentList = serverLists[i].identityHealths;
                HashSet<IdentityHealth> currentSet = currentList.ToHashSet();

                // Find duplicates in the current list
                var duplicates = currentList.GroupBy(item => item)
                                            .Where(group => group.Count() > 1)
                                            .Select(group => group.Key)
                                            .ToList();

                if (duplicates.Any())
                {
                    sb.AppendLine($"Server {serverLists[i].fromServerID} contains duplicates: {string.Join(", ", duplicates)}");
                }


                // Skip comparison for the reference list
                if (i == 0) continue;

                // Find differences
                var missingInCurrent = referenceSet.Except(currentSet).ToList();
                var extraInCurrent = currentSet.Except(referenceSet).ToList();

                if (missingInCurrent.Any() || extraInCurrent.Any())
                {
                    allListsMatch = false;
                    sb.AppendLine($"Identity Differences found on server {serverLists[i].fromServerID}:");

                    if (missingInCurrent.Any())
                    {
                        sb.AppendLine($"- Missing on server {serverLists[i].fromServerID}: {string.Join(", ", missingInCurrent)}");
                    }

                    if (extraInCurrent.Any())
                    {
                        sb.AppendLine($"- Extra on server {serverLists[i].fromServerID}: {string.Join(", ", extraInCurrent)}");
                    }
                }
            }

            if (allListsMatch)
            {
                sb.AppendLine("All lists match perfectly!");
            }
        }

        public static void CompareFactionLists(List<HealthCheckMsg> serverLists, StringBuilder sb)
        {
            if (serverLists == null || serverLists.Count < 2)
            {
                sb.AppendLine("Not enough lists to compare.");
                return;
            }

            // Use the first list as the reference
            var referenceList = serverLists[0].factionsHealth;
            HashSet<FactionHealth> referenceSet = referenceList.ToHashSet();

            bool allListsMatch = true;

            // Compare the reference list with each subsequent list
            for (int i = 0; i < serverLists.Count; i++)
            {
                var currentList = serverLists[i].factionsHealth;
                HashSet<FactionHealth> currentSet = currentList.ToHashSet();

                // Find duplicates in the current list
                var duplicates = currentList.GroupBy(item => item)
                                            .Where(group => group.Count() > 1)
                                            .Select(group => group.Key)
                                            .ToList();

                if (duplicates.Any())
                {
                    sb.AppendLine($"Server {serverLists[i].fromServerID} contains duplicates: {string.Join(", ", duplicates)}");
                }


                // Skip comparison for the reference list
                if (i == 0) continue;

                // Find differences
                var missingInCurrent = referenceSet.Except(currentSet).ToList();
                var extraInCurrent = currentSet.Except(referenceSet).ToList();

                if (missingInCurrent.Any() || extraInCurrent.Any())
                {
                    allListsMatch = false;
                    sb.AppendLine($"Faction Differences found on server {serverLists[i].fromServerID}:");

                    if (missingInCurrent.Any())
                    {
                        sb.AppendLine($"- Missing on server {serverLists[i].fromServerID}: {string.Join(", ", missingInCurrent)}");
                    }

                    if (extraInCurrent.Any())
                    {
                        sb.AppendLine($"- Extra on server {serverLists[i].fromServerID}: {string.Join(", ", extraInCurrent)}");
                    }
                }
            }

            if (allListsMatch)
            {
                sb.AppendLine("All lists match perfectly!");
            }
        }

        public static void CompareEconLists(List<HealthCheckMsg> serverLists, StringBuilder sb)
        {
            if (serverLists == null || serverLists.Count < 2)
            {
                sb.AppendLine("Not enough lists to compare.");
                return;
            }

            // Use the first list as the reference
            var referenceList = serverLists[0].economyHealth;
            HashSet<EconHealth> referenceSet = referenceList.ToHashSet();

            bool allListsMatch = true;

            // Compare the reference list with each subsequent list
            for (int i = 0; i < serverLists.Count; i++)
            {
                var currentList = serverLists[i].economyHealth;
                HashSet<EconHealth> currentSet = currentList.ToHashSet();

                // Find duplicates in the current list
                var duplicates = currentList.GroupBy(item => item)
                                            .Where(group => group.Count() > 1)
                                            .Select(group => group.Key)
                                            .ToList();

                if (duplicates.Any())
                {
                    sb.AppendLine($"Server {serverLists[i].fromServerID} contains duplicates: {string.Join(", ", duplicates)}");
                }


                // Skip comparison for the reference list
                if (i == 0) continue;

                // Find differences
                var missingInCurrent = referenceSet.Except(currentSet).ToList();
                var extraInCurrent = currentSet.Except(referenceSet).ToList();

                if (missingInCurrent.Any() || extraInCurrent.Any())
                {
                    allListsMatch = false;
                    sb.AppendLine($"Economy Differences found on server {serverLists[i].fromServerID}:");

                    if (missingInCurrent.Any())
                    {
                        sb.AppendLine($"- Missing on server {serverLists[i].fromServerID}: {string.Join(", ", missingInCurrent)}");
                    }

                    if (extraInCurrent.Any())
                    {
                        sb.AppendLine($"- Extra on server {serverLists[i].fromServerID}: {string.Join(", ", extraInCurrent)}");
                    }
                }
            }

            if (allListsMatch)
            {
                sb.AppendLine("All lists match perfectly!");
            }
        }

    }
}
