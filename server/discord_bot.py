# SPDX-License-Identifier: MIT
"""Boom Cube Discord 单文件机器人。Token 用环境变量 DISCORD_BOT_TOKEN，不要写进代码。"""
import os
import re
import aiohttp
import discord
from discord import app_commands

TOKEN = os.environ.get("DISCORD_BOT_TOKEN", "").strip()
CLAIM_API = "https://www.hunchun828.top/api/redeem/claim"
CLAIM_CHANNEL_ID = 1559965053376270337
CODE_RE = re.compile(r"(?<!\d)(\d{6})(?!\d)")


class BoomCubeBot(discord.Client):
    def __init__(self):
        intents = discord.Intents.default()
        intents.message_content = True
        proxy = (os.environ.get("DISCORD_PROXY") or os.environ.get("HTTPS_PROXY") or "").strip()
        super().__init__(intents=intents, proxy=proxy or None)
        self.tree = app_commands.CommandTree(self)

    async def setup_hook(self):
        await self.tree.sync()

    async def on_ready(self):
        print("Logged in as {0} ({0.id})".format(self.user), flush=True)
        print("Guilds:", ", ".join(g.name for g in self.guilds) or "(none)", flush=True)
        if not getattr(self, "_commands_synced", False):
            for guild in self.guilds:
                self.tree.copy_global_to(guild=guild)
                await self.tree.sync(guild=guild)
            self._commands_synced = True


bot = BoomCubeBot()


@bot.tree.command(name="ping", description="检查机器人是否在线")
async def ping(interaction: discord.Interaction):
    await interaction.response.send_message("pong")


@bot.tree.command(name="status", description="查看机器人状态")
async def status(interaction: discord.Interaction):
    latency = round(bot.latency * 1000)
    n = len(bot.guilds)
    await interaction.response.send_message(
        "在线 · 延迟 {0}ms · 服务器 {1} 个".format(latency, n)
    )


async def claim_code(code):
    timeout = aiohttp.ClientTimeout(total=10)
    async with aiohttp.ClientSession(timeout=timeout) as session:
        async with session.post(CLAIM_API, json={"code": code}) as resp:
            try:
                body = await resp.json(content_type=None)
            except Exception:
                body = None
    if isinstance(body, dict) and body.get("success"):
        return "领取成功"
    if isinstance(body, dict) and body.get("message"):
        return str(body.get("message"))
    return "网络异常，请稍后再试"


@bot.tree.command(name="claim", description="Claim gold")
@app_commands.describe(code="6-digit code")
async def claim_gold(interaction: discord.Interaction, code: str):
    await interaction.response.defer()
    try:
        text = await claim_code(code.strip())
    except Exception:
        text = "网络异常，请稍后再试"
    await interaction.followup.send(text)


@bot.event
async def on_message(message):
    if message.author.bot or message.channel.id != CLAIM_CHANNEL_ID:
        return
    found = CODE_RE.search(message.content or "")
    if not found:
        return
    try:
        text = await claim_code(found.group(1))
    except Exception:
        text = "网络异常，请稍后再试"
    try:
        await message.reply(text)
    except Exception:
        print("reply failed", flush=True)


def main():
    if not TOKEN:
        raise SystemExit("缺少环境变量 DISCORD_BOT_TOKEN")
    bot.run(TOKEN)


if __name__ == "__main__":
    main()
