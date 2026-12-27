-- Everything that the owner of the game sets after publishing. A number 0 means "not there yet": the shop then says «Скоро», a sound is taken from Roblox.
return {
	Version = "5.2",

	-- The names of real companies and models. false: invented ones are shown (Names.luau). With true you answer for the use of these trade marks yourself.
	RealNames = false,

	-- Game Passes. They change the look and the number of saves, never the numbers of the game.
	Patron = 0, -- five more accents and a star next to the name
	Archive = 0, -- eight places for campaigns instead of three
	-- Developer Products: thanks to the authors. The name of the buyer appears on the board.
	Tips = {
		{ id = 0, name = "Чашка кофе" },
		{ id = 0, name = "Новая видеокарта" },
		{ id = 0, name = "Стойка серверов" },
		{ id = 0, name = "Целый датацентр" },
	},

	-- Badges, given once for the first finished campaign, the first place and the first match.
	Badges = { Finish = 0, First = 0, Match = 0 },

	-- Sounds of the game from Game/Sounds, uploaded by the owner. Until then sounds of Roblox stand in, music is silent.
	Sounds = { click = 0, month = 0, ready = 0, record = 0, money = 0, bad = 0, era = 0, win = 0 },
	Music = { 0, 0, 0 }, -- morning, growth, night

	-- Saves in Studio go to a store of their own and only if "Enable Studio Access to API Services" is on.
	SaveInStudio = false,
}
