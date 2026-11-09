namespace MuWorld.Native.Core;

public static class MenuRules
{
    public static bool FullCombo(PlayRecord r) => r.Completed && !r.Interrupted && r.Summary.TotalUnits>0 && r.Summary.MaxCombo>=r.Summary.TotalUnits && r.Summary.Counts.GetValueOrDefault("MISS")==0;
    public static List<Song> Songs(IEnumerable<Song> songs,IEnumerable<PlayRecord> records,ISet<string> favorites,string filter,string difficulty,string search)
    {
        var runs=records.Where(r=>r.Mode=="standard").ToList();
        var matches=songs.Where(s=>s.Title.Contains(search,StringComparison.OrdinalIgnoreCase)||s.Genre.Contains(search,StringComparison.OrdinalIgnoreCase));
        matches=filter switch {
            "favorites"=>matches.Where(s=>favorites.Contains(s.Id)),
            "recent"=>matches.Where(s=>runs.Any(r=>r.SongId==s.Id)).OrderByDescending(s=>runs.Where(r=>r.SongId==s.Id).Max(r=>r.CreatedAt)),
            "unplayed"=>matches.Where(s=>!runs.Any(r=>r.SongId==s.Id)),
            "combo"=>matches.Where(s=>runs.Any(r=>r.SongId==s.Id&&r.Difficulty==difficulty&&r.Completed&&!r.Interrupted)&&!runs.Any(r=>r.SongId==s.Id&&r.Difficulty==difficulty&&FullCombo(r))),
            _=>matches
        };return matches.ToList();
    }
    public static bool ChallengePassed(string target,PlayRecord r) => r.Completed && !r.Interrupted && target switch {
        "clear"=>true,"accuracy90"=>r.Summary.Accuracy>=90,"accuracy95"=>r.Summary.Accuracy>=95,
        "combo50"=>r.Summary.MaxCombo>=50,"fullcombo"=>FullCombo(r),"hard"=>r.Difficulty=="hard",_=>false
    };
}
