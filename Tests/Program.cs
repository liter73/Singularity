// Without arguments the rules are checked. Reports print long automatic campaigns for balancing.
switch(args.FirstOrDefault()){
    case null:return CampaignTests.Run();
    case "--only":return CampaignTests.Run(args[1..]);
    case "--report":CampaignTests.Report();break;
    case "--tactics":CampaignTests.Tactics();break;
    default:Console.Error.WriteLine("Unknown report "+args[0]);return 2;
}
return 0;
