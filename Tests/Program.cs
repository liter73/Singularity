// Without arguments the rules are checked. Reports print long automatic campaigns for balancing.
switch(args.FirstOrDefault()){
    case null:return CampaignTests.Run();
    case "--only":return CampaignTests.Run(args[1..]);
    case "--report":CampaignTests.Report();break;
    case "--tactics":CampaignTests.Tactics(args.Length>1?Enum.Parse<Singularity.Mode>(args[1]):default);break; // of one start
    default:Console.Error.WriteLine("Unknown report "+args[0]);return 2;
}
return 0;
