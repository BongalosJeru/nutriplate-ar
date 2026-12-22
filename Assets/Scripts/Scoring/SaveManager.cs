using System;
using System.Collections.Generic;
using UnityEngine;

namespace NutriPlateAR.Scoring
{
    [Serializable]
    public class PlayerProgressData
    {
        public int totalScore = 0;
        public List<int> completedMissions = new List<int>();
        public List<int> unlockedMissions = new List<int> { 1 };
    }

    public static class SaveManager
    {
        private const string KEY_TOTAL_SCORE = "NutriPlate_TotalScore";
        private const string KEY_UNLOCKED_MISSIONS = "NutriPlate_UnlockedMissions";
        private const string KEY_COMPLETED_MISSIONS = "NutriPlate_CompletedMissions";
        private const string KEY_MISSION_SCORE_PREFIX = "NutriPlate_Score_";
        private const string KEY_MISSION_STARS_PREFIX = "NutriPlate_Stars_";

        public static void SaveMissionResult(int missionId, int score, int stars)
        {
            // Update best score
            int previousScore = PlayerPrefs.GetInt(KEY_MISSION_SCORE_PREFIX + missionId, 0);
            if (score > previousScore)
            {
                PlayerPrefs.SetInt(KEY_MISSION_SCORE_PREFIX + missionId, score);
            }

            // Update stars
            int previousStars = PlayerPrefs.GetInt(KEY_MISSION_STARS_PREFIX + missionId, 0);
            if (stars > previousStars)
            {
                PlayerPrefs.SetInt(KEY_MISSION_STARS_PREFIX + missionId, stars);
            }

            // Mark mission completed
            MarkMissionCompleted(missionId);

            // Unlock next mission
            int nextMission = missionId + 1;
            if (nextMission <= 3)
            {
                UnlockMission(nextMission);
            }

            RecalculateTotalScore();
            PlayerPrefs.Save();
        }

        public static void MarkMissionCompleted(int missionId)
        {
            string completed = PlayerPrefs.GetString(KEY_COMPLETED_MISSIONS, "");
            var set = new HashSet<string>(completed.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            set.Add(missionId.ToString());
            PlayerPrefs.SetString(KEY_COMPLETED_MISSIONS, string.Join(",", set));
        }

        public static bool IsMissionCompleted(int missionId)
        {
            string completed = PlayerPrefs.GetString(KEY_COMPLETED_MISSIONS, "");
            var set = new HashSet<string>(completed.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            return set.Contains(missionId.ToString());
        }

        public static void UnlockMission(int missionId)
        {
            string unlocked = PlayerPrefs.GetString(KEY_UNLOCKED_MISSIONS, "1");
            var set = new HashSet<string>(unlocked.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            set.Add(missionId.ToString());
            PlayerPrefs.SetString(KEY_UNLOCKED_MISSIONS, string.Join(",", set));
        }

        public static bool IsMissionUnlocked(int missionId)
        {
            if (missionId == 1) return true;
            string unlocked = PlayerPrefs.GetString(KEY_UNLOCKED_MISSIONS, "1");
            var set = new HashSet<string>(unlocked.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            return set.Contains(missionId.ToString());
        }

        public static int GetMissionBestScore(int missionId)
        {
            return PlayerPrefs.GetInt(KEY_MISSION_SCORE_PREFIX + missionId, 0);
        }

        public static int GetMissionStars(int missionId)
        {
            return PlayerPrefs.GetInt(KEY_MISSION_STARS_PREFIX + missionId, 0);
        }

        public static int GetTotalStars()
        {
            int total = 0;
            for (int i = 1; i <= 3; i++)
            {
                total += GetMissionStars(i);
            }
            return total;
        }

        public static int GetCompletedMissionsCount()
        {
            string completed = PlayerPrefs.GetString(KEY_COMPLETED_MISSIONS, "");
            var set = new HashSet<string>(completed.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            return set.Count;
        }

        public static int GetTotalScore()
        {
            return PlayerPrefs.GetInt(KEY_TOTAL_SCORE, 0);
        }

        private static void RecalculateTotalScore()
        {
            int total = 0;
            for (int i = 1; i <= 3; i++)
            {
                total += GetMissionBestScore(i);
            }
            PlayerPrefs.SetInt(KEY_TOTAL_SCORE, total);
        }

        public static void ResetProgress()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetString(KEY_UNLOCKED_MISSIONS, "1");
            PlayerPrefs.Save();
        }
    }
}

