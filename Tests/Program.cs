// Without arguments the rules are checked. Reports print long automatic campaigns for balancing.
switch(args.FirstOrDefault()){
    case null:return CampaignTests.Run();
    case "--report":CampaignTests.Report();break;
    case "--makers":CampaignTests.Makers();break;
    case "--labs":CampaignTests.Lab();break;
    case "--tools":CampaignTests.Kits();break;
    case "--open":CampaignTests.Open();break;
    case "--pace":CampaignTests.Pace();break;
    case "--starts":CampaignTests.Starts();break;
    default:Console.Error.WriteLine("Unknown report "+args[0]);return 2;
}
return 0;
